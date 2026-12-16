# Harekaze Battery Check 1.0
Extract the archive. Leave the main WLmouse screen open and restored with the wireless mouse awake. Run BatteryCheck.exe as your usual user, click Run check and verify any OCR result against the WLmouse app. Choose Save report to create Harekaze-battery.txt. Review it before sharing. Add the actual percentage in chat if the readout is missing or wrong.

This unsigned x64 diagnostic uses Windows HID metadata and standard battery usage fields. It checks read access to the A887 status interface. It never writes settings, requests elevation, records raw input or connects to the internet. Vendor-only battery protocols may give no reading. HID interface count is not a count of physical devices. A receiver can remain visible when its mouse is asleep.

The optional WLmouse display check renders the app client area in memory using PrintWindow and reads a narrow bottom strip using Windows OCR. It needs the layout shown in the reference screenshot. No screenshot is saved. The reported percentage may be incorrect. Verify it visually. The text report contains filtered hardware IDs, capabilities, access status and any readings. It excludes serial numbers, account names and full device paths.

Developer notes: run build.ps1 from this directory on Windows x64. BatteryCheck.exe --test creates check-test.txt with scan results and synthetic OCR fixtures. This diagnostic is separate from the main Harekaze release.
