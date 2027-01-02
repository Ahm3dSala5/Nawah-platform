#!/usr/bin/env bash
# End-to-end check against a running API: register, confirm, sign in, upload a lecture, read its slides.
set -euo pipefail
base=http://localhost:5080
log=${1:?path to the API log}

for _ in $(seq 60); do curl -sf "$base/api/config" >/dev/null && break; sleep 2; done

expect() { # status method path [curl args...]
  local want=$1 method=$2 path=$3; shift 3
  local got
  got=$(curl -s -o body.json -w '%{http_code}' -X "$method" "$base/$path" "$@")
  [[ $got == "$want" ]] || { echo "$method $path: expected $want, got $got"; cat body.json; exit 1; }
  echo "ok $method $path $got"
}
json=(-H 'Content-Type: application/json')

expect 200 GET ""
curl -sI "$base/js/app.js" | grep -qi "cache-control: no-cache" || { echo "static files can go stale"; exit 1; }
expect 404 GET no-such-page
grep -q "does not exist" body.json || { echo "404 page missing"; exit 1; }
expect 404 GET api/no-such-route
expect 200 GET api/config
expect 200 GET api/universities
[[ $(jq length body.json) -gt 100 ]] || { echo "universities missing"; exit 1; }
university=$(jq -r '.[0].id' body.json)
expect 200 GET "api/universities/$university/faculties"
faculty=$(jq -r '.[0].id' body.json)
account="{\"fullName\":\"Smoke Test\",\"email\":\"smoke@example.com\",\"password\":\"Passw0rd!123\",\"universityId\":\"$university\",\"facultyId\":\"$faculty\"}"
expect 400 POST api/auth/register "${json[@]}" -d '{"fullName":"","email":"bad","password":"1"}'
expect 202 POST api/auth/register "${json[@]}" -d "$account"
expect 409 POST api/auth/register "${json[@]}" -d "$account"

login='{"email":"smoke@example.com","password":"Passw0rd!123"}'
expect 403 POST api/auth/login "${json[@]}" -d "$login"
code=
for _ in $(seq 15); do code=$(grep -o 'verification code: [0-9]\{6\}' "$log" | tail -1 | grep -o '[0-9]\{6\}' || true); [[ -n $code ]] && break; sleep 1; done
[[ -n $code ]] || { echo "no verification code in the log"; exit 1; }
wrong=$([[ $code == 000000 ]] && echo 111111 || echo 000000)
verify() { echo "{\"email\":\"smoke@example.com\",\"code\":\"$1\"}"; }
expect 202 POST api/auth/resend-verification "${json[@]}" -d '{"email":"smoke@example.com"}'
expect 400 POST api/auth/verify-email "${json[@]}" -d "$(verify "$wrong")"
expect 200 POST api/auth/verify-email "${json[@]}" -d "$(verify "$code")"
[[ $(jq -r .accessToken body.json) != null ]] || { echo "verification did not sign in"; exit 1; }
expect 400 POST api/auth/verify-email "${json[@]}" -d "$(verify "$code")"
expect 200 POST api/auth/login "${json[@]}" -d "$login"
auth=(-H "Authorization: Bearer $(jq -r .accessToken body.json)")

for path in me me/profile me/export subscription folders lectures exams flashcards notes plan?from=2027-01-01\&to=2027-02-01 \
  groups progress/weak-concepts progress/analytics dashboard?today=2027-01-01 assistant/messages auth/sessions countries; do
  expect 200 GET "api/$path" "${auth[@]}"
done
country=$(jq -r '.[0].id' body.json)
expect 200 GET "api/countries/$country/universities" "${auth[@]}"
expect 200 PATCH api/me/profile "${auth[@]}" "${json[@]}" -d '{"completeOnboarding":true,"academicYear":2}'

printf 'Binary search trees keep keys ordered.\n\nHeaps keep the largest key at the root.\n' > lecture.txt
expect 200 POST api/lectures "${auth[@]}" -F file=@lecture.txt
job=$(jq -r .jobId body.json)
lecture=$(jq -r .lecture.id body.json)
for _ in $(seq 30); do
  expect 200 GET "api/jobs/$job" "${auth[@]}"
  status=$(jq -r .status body.json)
  [[ $status == Completed || $status == Failed ]] && break
  sleep 2
done
[[ $status == Completed ]] || { echo "extraction $status"; cat body.json; exit 1; }
expect 200 GET "api/lectures/$lecture/slides" "${auth[@]}"
[[ $(jq length body.json) -ge 1 ]] || { echo "no slides"; exit 1; }
expect 204 DELETE "api/lectures/$lecture" "${auth[@]}"

# A presentation is shown as it was made: one PDF page per slide, the hidden one included.
expect 200 POST api/lectures "${auth[@]}" -F "file=@$(dirname "$0")/fixtures/slides.pptx"
job=$(jq -r .jobId body.json)
deck=$(jq -r .lecture.id body.json)
for _ in $(seq 30); do
  expect 200 GET "api/jobs/$job" "${auth[@]}"
  status=$(jq -r .status body.json)
  [[ $status == Completed || $status == Failed ]] && break
  sleep 2
done
expect 200 GET "api/lectures/$deck/slides" "${auth[@]}"
[[ $(jq length body.json) == 3 ]] || { echo "expected 3 slides"; exit 1; }
for _ in 1 2; do # converted on the first request, cached for the second
  expect 200 GET "api/lectures/$deck/preview" "${auth[@]}"
  [[ $(pdfinfo body.json | awk '/^Pages:/ {print $2}') == 3 ]] || { echo "preview pages do not match the slides"; exit 1; }
done
expect 401 GET "api/lectures/$deck/preview"
expect 204 DELETE "api/lectures/$deck" "${auth[@]}"

# A Word document becomes one slide per rendered page, with Arabic in reading order. The old .doc
# format goes through the converter for its text as well.
for name in notes.docx notes.doc; do
  expect 200 POST api/lectures "${auth[@]}" -F "file=@$(dirname "$0")/fixtures/$name"
  job=$(jq -r .jobId body.json)
  document=$(jq -r .lecture.id body.json)
  for _ in $(seq 60); do
    expect 200 GET "api/jobs/$job" "${auth[@]}"
    status=$(jq -r .status body.json)
    [[ $status == Completed || $status == Failed ]] && break
    sleep 2
  done
  [[ $status == Completed ]] || { echo "$name extraction $status"; cat body.json; exit 1; }
  expect 200 GET "api/lectures/$document/slides" "${auth[@]}"
  slides=$(jq length body.json)
  [[ $slides == 2 ]] || { echo "$name: expected 2 pages, got $slides"; cat body.json; exit 1; }
  jq -r '.[0].text' body.json | grep -q "شجرة البحث الثنائية" || { echo "$name: first page text"; cat body.json; exit 1; }
  jq -r '.[1].text' body.json | grep -q "أكبر مفتاح في الجذر" || { echo "$name: second page text"; cat body.json; exit 1; }
  expect 200 GET "api/lectures/$document/preview" "${auth[@]}"
  [[ $(pdfinfo body.json | awk '/^Pages:/ {print $2}') == 2 ]] || { echo "$name: preview pages"; exit 1; }
  expect 204 DELETE "api/lectures/$document" "${auth[@]}"
done
expect 204 DELETE api/me "${auth[@]}" "${json[@]}" -d '{"password":"Passw0rd!123"}'
