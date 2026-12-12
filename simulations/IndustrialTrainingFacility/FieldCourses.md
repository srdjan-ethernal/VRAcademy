# North Works field courses

The three assignments use one Unity WebGL build of the same hall. The portal supplies the assigned scenario; there is no course picker inside an assessment.

| Course | Zone and role | Public guidance used for the lesson |
| --- | --- | --- |
| Forklift Safety | Review a dispatch order, truck defects, load stability, the crossing and receiving rack. This is not driver authorization. | [HSE: managing lift trucks](https://www.hse.gov.uk/workplacetransport/lift-trucks/managing-lift-trucks.htm) |
| Confined Space Entry | Review a permit from outside V-204, avoid unnecessary entry, recognize missing controls and escalate a rescue drill without entering. | [HSE: confined spaces](https://www.hse.gov.uk/confinedspace/introduction.htm) |
| Gas Leak Response | Review a remote alarm, withdraw, report from safety, account for personnel and maintain the exclusion until authorized release. | [Gas Networks Ireland: suspected leak](https://www.gasnetworks.ie/gas-safety/do-you-smell-gas) |

Each course has six practical decisions, two simulated record IDs and ten bilingual exam questions. Five questions are drawn for an attempt, one per topic. Four correct answers pass. A course-completion certificate is not a licence or practical authorization. A competent site safety professional should validate the local emergency plan, roles and assessment before employee use.

## Run or rebuild

Serve `unity/field-training/` over HTTP and open `index.html?Scenario=forklift-safety&Language=en`. Other accepted scenario codes are `confined-space-entry` and `gas-leak-response`; use `Language=sr` for Serbian. Direct previews do not write to the portal.

To record an assessment, assign that course in the portal and start it from the worker's account. The API checks the organization, worker, enrollment, exam ID and course before grading. Retrying a submission returns the first recorded result. Working at Heights retains its existing build and endpoint.

Open the supplied Unity project in 6000.5.1f1 with WebGL support and select **VR Academy > North Works > Build three field courses for portal**. The build writes directly to `unity/field-training/`. Keep its loader and hashed binaries together. The field banks are in `Unity/Assets/WebGLTemplates/Heights/field-lessons.js`.

From the repository root, run `dotnet run --project tools/CourseAvailabilityChecks -- --browser` to exercise portal assignments, the compiled player and certificate issuance with disposable data. Playwright and a compatible Chromium browser are required.
