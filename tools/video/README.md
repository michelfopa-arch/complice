# tools/video: the marketing videos, made from their scripts (roadmap #53)

No one records anything. From a script in `docs/marketing/videos/<video-id>.<lang>.md` the tool makes:

- the **narration**: Azure AI Speech neural voices (`fr-CA-SylvieNeural`, `en-CA-ClaraNeural`), one request per
  sentence through the REST API with SSML (initials such as "C N E S S T" are read letter by letter);
- the **pictures**: each DIAPO / SLIDE scene as a branded slide (the app's own colours and fonts from
  `src/Complice.Web/wwwroot/css/site.css`; Québec terracotta, never the Ontario look), its lines appearing as the
  narration reaches them; each APP / PHONE scene filmed in a real browser on a demo business ("Café Beaubien",
  made-up people, example.com addresses) in a test copy of the app, with a drawn pointer;
- the **subtitles** (`.srt`), timed on each spoken sentence;
- the **MP4** (1920 x 1080, H.264 + AAC, 30 fps) through ffmpeg, and a 1280 x 720 **thumbnail**.

Files go to `%USERPROFILE%\Videos\Complice\<video-id>\<lang>\` (a work area: large media never go in Git). The
finished MP4, SRT and thumbnail go to the private `media` container in Azure Storage with `-Upload`.

## Once per laptop

```powershell
winget install --id Gyan.FFmpeg -e --scope user      # ffmpeg and ffprobe
az login
./scripts/azure-speech.ps1                           # the Speech resource (free tier F0 when available)
./scripts/db-publish.ps1 -Database Complice_Dev7     # a database of its own for the demo business
```

## Make a video

```powershell
./tools/video/make-video.ps1 -Video 01-quebec-employer-obligations -Language fr
./tools/video/make-video.ps1 -Video 01-quebec-employer-obligations -Language fr,en -Upload
./tools/video/make-video.ps1 -Video 02-harassment-policy-5-minutes -Language en -Scenes 3,4 -SkipBuild   # redo some scenes, to check
```

`make-video.ps1` builds the app to a temp folder and starts it on port 5277 with database `Complice_Dev7` and its own
mail and file folders: the owner's dev app (port 7180) and database `Complice` are never touched. The Speech key is
read with `az cognitiveservices account keys list` into the process's memory only: never shown, never saved.

## Files

| File | What it does |
|---|---|
| `make-video.ps1` | starts the test app, reads the Speech key, runs `make.mjs` for each video and language, uploads |
| `make.mjs` | one video: narration, slides, filming, segments, MP4, SRT, thumbnail, `timings.json` (scene starts, for chapters) |
| `script.mjs` | reads a script's scene table |
| `speech.mjs` | Azure AI Speech (cached in `Videos\Complice\.speech-cache` by the hash of the SSML) |
| `slides.mjs` | slide, end screen and thumbnail HTML |
| `recorder.mjs` | Chrome screencast frames and the "person" who points, clicks, types and scrolls |
| `recipes/<video-id>.mjs` | what each APP / PHONE scene does in the app; `recipes/demo.mjs` creates the demo business |

A new video needs its script (scene table as in the existing ones) and, when it films the app, a recipe with one
entry per APP / PHONE scene. Check the result before upload: extract frames
(`ffmpeg -ss 30 -i video.mp4 -frames:v 1 frame.png`) and compare the duration with `timings.json`.

The end screen leaves the right side free for YouTube's "next video" element and says "link in the description"
instead of a site address, until the Québec domain is chosen.
