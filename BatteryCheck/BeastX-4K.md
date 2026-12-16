# WLmouse Beast X 4K wireless battery read (36A7:A887)

I captured the official Windows app polling this receiver while the mouse was wireless and unplugged. Its display showed 72%. With the app fully closed, a standalone Windows HID probe later returned two checksum-valid readings of 71%, three seconds apart. The 71% readings have not been cross-checked against the vendor display.

## Interface and transaction

- USB VID:PID 36A7:A887, MI_00, Col05, usage page FF1C, usage 0092.
- Input and output reports are each 64 bytes including report ID 04. All offsets below are zero-based and include that ID.
- Open the collection shared read/write. Queue a 64-byte input read before calling HidD_SetOutputReport. The output is 04 64 6F 1A 06 followed by 59 zero bytes. No other vendor commands were needed.
- Accept 64-byte input reports with byte 0 = 04, bytes 3 and 4 = 1A 06, a valid checksum and byte 8 in 0..100. Ignore unrelated input. The probe allowed about 850 ms for replies.
- Bytes 1–2 contain a little-endian CRC-16/MODBUS over bytes 3 through 31 inclusive. Initial value FFFF, reflected polynomial A001, no final XOR. The request CRC is 6F64. The captured response CRC is 52B1.
- Byte 8 is the battery percentage directly. For the captured sample 0x48 = 72 decimal.

## Captured 72% input report (hex)

    04 B1 52 1A 06 00 00 00 48 00 00 00 00 00 00 00
    00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
    14 FF 00 00 00 00 00 00 00 00 00 00 00 00 00 00
    00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00

The three repeated captured reads arrived 7–8 ms after the requests. The vendor app polled about every three seconds. Harekaze uses a one-minute interval. Charging, sleep, disconnect behaviour, wired mode and other firmware or product IDs remain unverified. Do not infer a charging flag from this sample.
