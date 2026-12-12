# Working at Heights | North Works M-01

Standalone English/Serbian training preview built with Unity 6000.5.1f1 WebGL. The 3D hall, task state and scoring run locally in the player. Browser controls provide the projected observation points, accessible forms and language selection. No account or internet service is required once the build is served.

## Try the course

From the extracted build folder (the one containing `index.html` and `Build/`), run:

```sh
python -m http.server 8096 --bind 127.0.0.1
```

Open [the local course](http://127.0.0.1:8096/) in a WebGL 2-capable browser. Use `?Language=sr` for Serbian or switch language during the lesson. Do not open the HTML via a `file://` URL. With another static host, serve the entire directory, preserve relative paths and serve `.wasm` as `application/wasm`. This build is uncompressed on disk and does not require Brotli headers.

## Learning flow

1. Review the work order, keep the ground-level task below and enter the first equipment ID from the scene.
2. Protect the pedestrian aisle underneath and confirm the site's rescue arrangements.
3. Identify damaged webbing and withdraw the training sample.
4. Hold platform access when the gate fails. The simulated repair and competent release precede platform entry.
5. Secure the loose wrench and read the second ID from the protected side.
6. Respond to the adjacent bay's drill by activating the agreed rescue plan.

Practice allows correction before moving on. The final test draws one question from each of five topics in a ten-question bank and shuffles question and answer order. Four of five correct answers (80%) pass. Feedback and answer review appear after submission of the fifth answer. Retakes include at least one different question. The result belongs only to the current page session; reloading starts a new session.

The exercise draws on the UK HSE's [hierarchy of controls](https://www.hse.gov.uk/work-at-height/step-by-step-guide.htm) and [work-at-height overview](https://www.hse.gov.uk/work-at-height/introduction.htm). It is an awareness and decision-making exercise, not practical equipment certification or authorization to work at height. Have the responsible safety professional adapt and approve it before using it for employee assessment.

## Rebuild and verify

- In the supplied Unity project select **VR Academy > North Works > Build Working at Heights preview**. Output: `Builds/WorkingAtHeights/` next to this document. The separate environment-review scene is not overwritten.
- The standalone scene is `Assets/Heights/WorkingAtHeights.unity`. Lesson progression is in `HeightsAttempt.cs`, 3D interactions in `HeightsTraining.cs` and the localized browser presentation in `Assets/WebGLTemplates/Heights/`.
- With Node and Playwright installed, run `node Tools/check-heights.cjs http://127.0.0.1:8096/`. For a system Chromium browser, set `BROWSER_PATH` to its executable. This exercises the actual WASM player (including a wrong equipment ID, practice corrections, both sides of the passing threshold, retakes and a mobile viewport).
- To update the portal after a rebuild, copy the contents of `Builds/WorkingAtHeights/` to `unity/working-at-heights/`. Keep the loader, hashed binaries and HTML from the same build.
- Opening the build directly is practice only. When launched from a worker's assignment in My Portal, the final five answers go to the authenticated `heights-test` endpoint. A failed attempt records its score without a certificate; a pass issues one verifiable course-completion certificate for the assignment. Use My Portal to start a fresh attempt after a failure.
- From the repository root, run `dotnet run --project tools/CourseAvailabilityChecks -- --browser` with Playwright and Chromium available to exercise the portal, real WebGL player and API together.
