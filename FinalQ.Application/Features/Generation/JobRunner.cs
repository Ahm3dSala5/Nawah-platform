using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using FinalQ.Application.Abstractions;
using FinalQ.Application.Common;
using FinalQ.Application.Exams;
using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Generation;

public class JobRunner(IUnitOfWork uow, IAiClient ai, IFileStorage storage, ISlideExtractor extractor,
    QuestionGenerator questions, UsageService usage)
{
    private const int MaxSlides = 1000;
    private const int MaxLectureChars = 150_000;

    public async Task RunAsync(Guid jobId, CancellationToken ct)
    {
        var job = await uow.Repository<AiJob>().GetByIdAsync(jobId, ct);
        if (job is null || job.Status is JobStatus.Completed or JobStatus.Failed) return;
        job.Status = JobStatus.Running;
        await uow.SaveChangesAsync(ct);

        switch (job.Type)
        {
            case JobType.Extract: await ExtractAsync(job, ct); break;
            case JobType.Questions: await QuestionsAsync(job, ct); break;
            case JobType.Exam: await ExamAsync(job, ct); break;
            case JobType.Flashcards: await FlashcardsAsync(job, ct); break;
            case JobType.Document: await DocumentAsync(job, ct); break;
        }

        job.Status = JobStatus.Completed;
        await uow.SaveChangesAsync(ct);
    }

    public async Task FailAsync(Guid jobId, string message, CancellationToken ct)
    {
        var job = await uow.Repository<AiJob>().GetByIdAsync(jobId, ct);
        if (job is null) return;
        job.Status = JobStatus.Failed;
        job.Error = message;
        if (job.Type == JobType.Extract &&
            await uow.Repository<Lecture>().GetByIdAsync(job.TargetId, ct) is { } lecture)
            lecture.Status = MaterialStatus.Failed;
        if (job.Type == JobType.Exam && await uow.Repository<Exam>().GetByIdAsync(job.TargetId, ct) is { } exam)
            exam.Status = ExamStatus.Failed;
        await uow.SaveChangesAsync(ct);
    }

    private async Task ExtractAsync(AiJob job, CancellationToken ct)
    {
        var lecture = await uow.GetOwnedAsync<Lecture>(job.OwnerId, job.TargetId, ct);
        lecture.Status = MaterialStatus.Processing;
        await uow.SaveChangesAsync(ct);

        await using var file = storage.OpenRead(lecture.StorageKey);
        var texts = await extractor.ExtractAsync(file, Path.GetExtension(lecture.FileName).ToLowerInvariant(), ct);
        if (texts.Count is 0 or > MaxSlides) throw new InvalidDataException("Unsupported number of slides.");

        var limits = await usage.LimitsAsync(job.OwnerId, ct);
        if (texts.Count > limits.SlidesPerFile)
            throw new InvalidDataException($"Your plan allows up to {limits.SlidesPerFile} slides per file.");

        // A restarted job may find slides from the interrupted run.
        if (!await uow.Owned<Slide>(job.OwnerId).AnyAsync(s => s.LectureId == lecture.Id, ct))
            for (var i = 0; i < texts.Count; i++)
                await uow.Repository<Slide>().AddAsync(
                    new Slide { OwnerId = job.OwnerId, LectureId = lecture.Id, Number = i + 1, Text = texts[i] }, ct);

        lecture.SlideCount = texts.Count;
        lecture.Status = MaterialStatus.Ready;
    }

    private async Task QuestionsAsync(AiJob job, CancellationToken ct)
    {
        var r = Payload<GenerateQuestionsRequest>(job);
        var from = r.FromSlide ?? 1;
        var to = r.ToSlide ?? int.MaxValue;
        var slides = await uow.Owned<Slide>(job.OwnerId)
            .Where(s => s.LectureId == job.TargetId && s.Number >= from && s.Number <= to)
            .OrderBy(s => s.Number).ToListAsync(ct);

        job.Total = slides.Count;
        foreach (var slide in slides)
        {
            if (await questions.HasContentAsync(slide, ct))
                await questions.ForSlideAsync(slide, r.PerSlide, r.Types!, r.Difficulty!.Value, r.Language!, ct);
            job.Done++;
            await uow.SaveChangesAsync(ct);
        }
    }

    // Uses the questions the student already has, then generates what is missing
    // from slides spread evenly across the chosen lectures.
    private async Task ExamAsync(AiJob job, CancellationToken ct)
    {
        var r = Payload<CreateExamRequest>(job);
        var exam = await uow.GetOwnedAsync<Exam>(job.OwnerId, job.TargetId, ct);
        var lectureIds = r.LectureIds!;

        var query = uow.Owned<Question>(job.OwnerId)
            .Where(q => lectureIds.Contains(q.LectureId) && r.Types!.Contains(q.Type) && q.ReportReason == null);
        if (r.Difficulty != Difficulty.Mixed) query = query.Where(q => q.Difficulty == r.Difficulty);
        var pool = await query.ToListAsync(ct);

        job.Total = r.Count;
        if (pool.Count < r.Count)
        {
            var slides = await uow.Owned<Slide>(job.OwnerId).Where(s => lectureIds.Contains(s.LectureId))
                .ToListAsync(ct);
            var covered = pool.Select(q => q.SlideId).ToHashSet();
            var shuffled = slides.ToArray();
            Random.Shared.Shuffle(shuffled);
            // Interleave lectures, preferring slides that have no question yet.
            var order = shuffled.GroupBy(s => s.LectureId)
                .SelectMany(g => g.OrderBy(s => covered.Contains(s.Id)).Select((s, rank) => (s, rank)))
                .OrderBy(x => x.rank).Select(x => x.s);
            foreach (var slide in order)
            {
                if (pool.Count >= r.Count) break;
                if (!await questions.HasContentAsync(slide, ct)) continue;
                var wanted = Math.Min(Math.Max(1, (r.Count - pool.Count) / Math.Max(1, slides.Count)), 5);
                // Out of quota: build the exam from what already exists.
                if (await usage.RemainingAsync(job.OwnerId, UsageMetric.Questions, ct) == 0) break;
                pool.AddRange(await questions.ForSlideAsync(
                    slide, wanted, r.Types!, r.Difficulty!.Value, r.Language!, ct));
                job.Done = Math.Min(pool.Count, r.Count);
                await uow.SaveChangesAsync(ct);
            }
        }
        if (pool.Count == 0) throw new InvalidDataException("No questions could be generated from these lectures.");

        var picked = pool.ToArray();
        Random.Shared.Shuffle(picked);
        await uow.RemoveWhereAsync(uow.Owned<ExamQuestion>(job.OwnerId).Where(q => q.ExamId == exam.Id), ct);
        var number = 1;
        foreach (var question in picked.Take(r.Count))
            await uow.Repository<ExamQuestion>().AddAsync(new ExamQuestion
            {
                OwnerId = job.OwnerId, ExamId = exam.Id, QuestionId = question.Id, Order = number++
            }, ct);
        job.Done = job.Total = number - 1;
        exam.Status = ExamStatus.Ready;
    }

    private async Task FlashcardsAsync(AiJob job, CancellationToken ct)
    {
        var r = Payload<FlashcardJob>(job);
        var (material, slides) = await MaterialAsync(job, ct);
        var reply = await ai.CompleteAsync(
            $"You create study flashcards. {QuestionGenerator.Guard} " +
            "Reply with only a JSON array of {\"front\", \"back\", \"slide\": number}.",
            [new AiTurn("user", $"Create {r.Count} flashcards in language '{r.Language}'.\n{material}")],
            null, 8192, ct);
        using var document = Json.ParseArray(reply);
        foreach (var item in document.RootElement.EnumerateArray().Take(r.Count))
        {
            var front = item.Text("front");
            var back = item.Text("back");
            if (front.Length == 0 || back.Length == 0) continue;
            Slide? slide = null;
            if (item.TryGetProperty("slide", out var n) && n.ValueKind == JsonValueKind.Number &&
                n.TryGetInt32(out var number))
                slide = slides.FirstOrDefault(s => s.Number == number);
            await uow.Repository<Flashcard>().AddAsync(new Flashcard
            {
                OwnerId = job.OwnerId, LectureId = job.TargetId, SlideId = slide?.Id, Front = front, Back = back
            }, ct);
        }
    }

    private async Task DocumentAsync(AiJob job, CancellationToken ct)
    {
        var r = Payload<DocumentJob>(job);
        var (material, _) = await MaterialAsync(job, ct);
        var task = r.Kind switch
        {
            DocumentKind.Summary => "a short summary with the key points and definitions",
            DocumentKind.DetailedSummary => "a detailed summary by section, including terms, laws and equations",
            DocumentKind.MindMap => "a mind map as a nested Markdown list",
            DocumentKind.Tables => "comparison, definition and quick-review tables",
            _ => "a study guide with learning objectives, main topics, key concepts and points to review"
        };
        var content = await ai.CompleteAsync(
            $"You prepare study material in Markdown. {QuestionGenerator.Guard} Cite slide numbers like [slide 3].",
            [new AiTurn("user", $"Write {task} in language '{r.Language}'.\n{material}")], null, 8192, ct);
        await uow.Repository<StudyDocument>().AddAsync(new StudyDocument
        {
            OwnerId = job.OwnerId, LectureId = job.TargetId, Kind = r.Kind, Language = r.Language, Content = content
        }, ct);
    }

    private async Task<(string Text, List<Slide> Slides)> MaterialAsync(AiJob job, CancellationToken ct)
    {
        var slides = await uow.Owned<Slide>(job.OwnerId).Where(s => s.LectureId == job.TargetId)
            .OrderBy(s => s.Number).ToListAsync(ct);
        var text = new StringBuilder();
        foreach (var slide in slides)
            text.Append($"<slide number=\"{slide.Number}\">\n{slide.Text}\n</slide>\n");
        if (slides.All(s => s.Text.Length == 0))
            throw new InvalidDataException("This lecture has no extractable text.");
        // Refuse rather than silently summarising only part of a lecture.
        if (text.Length > MaxLectureChars)
            throw new InvalidDataException("This lecture is too long to process at once.");
        return (text.ToString(), slides);
    }

    private static T Payload<T>(AiJob job) => JsonSerializer.Deserialize<T>(job.Payload, Json.Web)!;
}
