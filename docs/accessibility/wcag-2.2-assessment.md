# Claim Statement Generator: WCAG 2.2 AA assessment

**Assessed:** 8 December 2026  
**Verdict:** The sampled web interface does not conform to WCAG 2.2 Level AA.

| Pass | Fail | Not applicable | Not tested | Criteria met |
| ---: | ---: | ---: | ---: | ---: |
| 16 | 18 | 15 | 6 | 31 of 55 (56%) |

The percentage counts passes and criteria that do not apply. It measures assessment progress for the sample, not whole-product conformance.

## Scope and evidence

- Six desktop states from the local test container: Home, Configuration, Scheme Year, Suppressions without management controls, the empty Generation Errors page, and the Generation Log.
- Four desktop states and two 320 CSS-pixel states on a separate mock host using synthetic data. These covered management controls, bulk and manual uploads, populated errors and log entries, and mobile Home and Log. Mock-host findings have not all been reproduced in the container.
- Scans used Microsoft Edge 158 and axe-core 4.14.1, supplemented by source review, keyboard checks and manual measurements. The separate HTML report passed its axe, reflow, skip-link and print checks.
- No screen reader, voice control or other browser was tested. Generated PDFs, DOCX samples and email were not assessed. Hosted Entra sign-in was not tested: Microsoft controls the hosted pages and the organisation controls tenant authentication settings.

The [HTML report](./wcag-2.2-report.html), [verdict file](./wcag-assessment.json), [summary JSON](./wcag-2.2-summary.json), and scan results for the [real container](./wcag-scan-results.json), [synthetic desktop states](./wcag-scan-synthetic-results.json) and [synthetic mobile states](./wcag-scan-synthetic-mobile-results.json) are included here. Captured HTML in the real-container scan has been redacted because it may contain test data; findings and counts remain intact. Original evidence and screenshots remain private. The [scan configurations](../../tests/Accessibility/) describe the sample and contain no credentials.

## Confirmed failures

| Issue | WCAG criteria | Recommended fix | Owner input |
| --- | --- | --- | --- |
| A11Y-08 | 2.1.1 | Make both file pickers reachable and operable by keyboard. | Control appearance |
| A11Y-13 | 3.3.4 | Offer review and confirmation or reliable undo for suppression removal. | Workflow |
| A11Y-01 | 1.3.1, 2.5.3, 3.3.2, 4.1.2 | Add missing field labels and associate them with the controls. | Not flagged |
| A11Y-07 | 1.1.1, 4.1.2 | Name the mobile menu button and expose its expanded state. | Label |
| A11Y-09 | 1.4.10 | Replace the upload layout table with fields that stack at 320 CSS pixels. | Responsive layout |
| A11Y-02 | 1.4.11 | Raise field-boundary and focus-indicator contrast to at least 3:1 against adjacent colours. | Styling |
| A11Y-15 | 1.4.3 | Raise Search button text contrast from 4.10:1 to at least 4.5:1. | Button colours |
| A11Y-04 | 1.4.3 | Raise affected link contrast on white from 3.63:1 to at least 4.5:1. | Link colours |
| A11Y-03 | 1.4.4 | Remove the viewport zoom cap and verify 200% zoom. | Not flagged |
| A11Y-10 | 2.4.3 | Restore focus to a meaningful control or heading after removal. | Focus behaviour |
| A11Y-11 | 3.3.1 | Identify the missing or invalid fields in bulk-upload errors. | Error wording |
| A11Y-12 | 3.3.3 | Explain the expected format in manual-upload errors, including the 10-digit FRN requirement. | Instructions and wording |
| A11Y-17 | 2.4.4 | Name archived statement links descriptively or provide programmatically associated context. | Link wording |
| A11Y-05 | 2.4.2 | Give each page a distinctive title. | Title wording |
| A11Y-14 | 2.4.5 | Provide a second way to find Scheme Year Configuration. | Navigation design |
| A11Y-06 | 4.1.3 | Announce updated results and other dynamic status text through persistent status regions. | Announcement wording |
| A11Y-16 | 1.3.1 | Mark panel titles up as headings. | Review any visual change |

## Why six criteria are still open

| Criterion | Evidence and what remains |
| --- | --- |
| 1.4.1 Use of Color | Static pages were reviewed, but selected, validation and status states were not systematically checked for meaning conveyed only by colour. This is a manual review gap, not a tooling blocker. |
| 1.4.12 Text Spacing | The scanner applied the required spacing and found no new clipping. A visual and functional check is still needed, particularly where the upload layout already overflows and for dynamic messages. |
| 2.2.1 Timing Adjustable | The approved cookie enabled page access but did not establish effective app or Entra session limits. Confirm the test policy and observe expiry, warnings and any extension options with a disposable session. |
| 2.4.7 Focus Visible | Automated Tab sweeps ran, but visual verification of focus indicators across the relevant states was incomplete. Low focus contrast is separately recorded under 1.4.11. |
| 3.2.6 Consistent Help | The Log and shared error view mention the Service Desk. Source review found plain-text references, not contact details or a direct help mechanism. Verify the rendered error state and check whether the deployed pages add any repeated help mechanism before closing this verdict. |
| 3.3.7 Redundant Entry | The read-only scan did not run submission and recovery flows end to end. Test with synthetic records and isolated handlers that cannot write to shared data, send mail or initiate generation. |
