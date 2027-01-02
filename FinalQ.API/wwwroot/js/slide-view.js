// The lecture as its author made it: PDF pages (every other document arrives as PDF) drawn with pdf.js, images as they are.
const PDFJS = 'https://cdn.jsdelivr.net/npm/pdfjs-dist@6.2.108/';
const originals = { id: null, source: null };

const hasOriginal = lecture => /\.(pdf|pptx?|odp|docx?|odt|rtf|txt|png|jpe?g)$/i.test(lecture.fileName);
const isTextDocument = lecture => /\.(docx?|odt|rtf|txt)$/i.test(lecture.fileName);

// Keeps the last opened lecture, so coming back to the studio does not download it again.
function openOriginal(lecture) {
  if (originals.id === lecture.id) return originals.source;
  originals.source?.then(s => s.close(), () => {});
  originals.id = lecture.id;
  originals.source = loadOriginal(lecture);
  originals.source.catch(() => { if (originals.id === lecture.id) originals.id = null; });
  return originals.source;
}

async function loadOriginal(lecture) {
  const blob = await apiBlob(`lectures/${lecture.id}/preview`);
  if (blob.type.startsWith('image/')) {
    const url = URL.createObjectURL(blob);
    return {
      count: 1,
      page: async () => Object.assign(new Image(), { src: url, alt: L('Lecture image', 'صورة المحاضرة') }),
      close: () => URL.revokeObjectURL(url)
    };
  }
  const pdfjs = await import(PDFJS + 'legacy/build/pdf.min.mjs');
  pdfjs.GlobalWorkerOptions.workerSrc = PDFJS + 'legacy/build/pdf.worker.min.mjs';
  const task = pdfjs.getDocument({
    data: new Uint8Array(await blob.arrayBuffer()), isEvalSupported: false,
    cMapUrl: PDFJS + 'cmaps/', cMapPacked: true, standardFontDataUrl: PDFJS + 'standard_fonts/'
  });
  const document_ = await task.promise;
  return {
    count: document_.numPages,
    page: async number => {
      const page = await document_.getPage(Math.min(number, document_.numPages));
      // Wide enough to stay sharp on a large screen or when a phone is zoomed.
      const viewport = page.getViewport({ scale: 1600 / page.getViewport({ scale: 1 }).width });
      const canvas = Object.assign(document.createElement('canvas'), { width: viewport.width, height: viewport.height });
      canvas.setAttribute('role', 'img');
      canvas.setAttribute('aria-label', L(`Slide ${number}. Its text is in the Text view.`, `شريحة ${number}. النص في عرض «النص».`));
      await page.render({ canvas, canvasContext: canvas.getContext('2d'), viewport }).promise;
      return canvas;
    },
    close: () => task.destroy()
  };
}
