# 🎭 MaskURL Tool

**MaskURL** is a stealthy URL obfuscation tool that hides a real destination (the Original URL) behind a trusted-appearing Mask host. It's built for educational, penetration testing, and demonstration purposes — helping you understand how social engineering tricks like URL masking work.

---

![image](https://github.com/user-attachments/assets/877cbe5b-f132-48a6-b0c8-fdbb660c4ece)

---
## 🚀 Features

- 🎭 Hides the Original URL in a percent-encoded Encoded destination parameter on a trusted-appearing Mask host — no userinfo (`@`) trick, plus cosmetic Trust parameters and a fresh Per-link token on every link
- 📦 Batch mode: paste one recipient per line and get exactly one uniquely tokenized Masked URL per recipient, with per-row copy and plain-list export (one URL per line) for mail-sending workflows; bad rows are rejected individually with a plain-language message
- 🔁 Reference Forwarder for a mask host you control: decodes the destination, waits silently, then hands off to the payload — no page ever opens on the clicker's PC; optional scanner cloaking, off by default (see `docs/forwarder.md`)
- 🧼 Clean WPF GUI with XAML design (C#)
- 🧠 Smart formatting to prevent broken URLs
- ⚠️ Warns users about malformed inputs
- 💻 Beginner-friendly & open source

---

## 🖼 Example

**Original URL:**
https://your-tunnel-url.serveo.net/login

**Masked Output** (shape; every link carries its own Per-link token and Trust parameters):
https://apis.google.com/c9388f7f38e6f5c4?encoded_url=https%3A%2F%2Fyour-tunnel-url.serveo.net%2Flogin&session_id=sess_786e2e6ad17ef50e&auth_token=d65a68addaf85aea9812291c60ebe514&cookie_id=ck_3ed1abe0b85d&status=verified

---

## 🔁 Reference Forwarder

Masked links only hand over for real on a mask host you control. `MaskURL.Forwarder` is the reference server to stand up on one: it waits the configured delay silently, then delivers the payload with a bare redirect — no page ever opens on the clicker's PC. Scanner cloaking is an optional flag, off by default.

Deployment notes, options, and a local smoke test live in [`docs/forwarder.md`](docs/forwarder.md).

---

## 📦 Run on Windows (no installation)

`MaskURL.exe` is a single-file self-contained executable: copy it to any x64 Windows PC and double-click — no .NET runtime needed, nothing else to install. Download it from [Releases](https://github.com/rockss111/MaskURL/releases) (or the latest CI artifact `MaskURL-windows-exe`), or build it yourself with `tools/publish-windows.sh <output-dir>`. The clean-machine smoke procedure lives in [`docs/testing.md`](docs/testing.md).

---

## ⚠️ Disclaimer

> This tool is strictly for educational, ethical hacking, and cybersecurity awareness purposes.  
> Do **NOT** use it for phishing, illegal activity, or malicious intent.  
> You are responsible for how you use this tool. Stay legal, stay smart.

---

## 🛠 Tech Stack

- C#
- .NET (WPF)
- XAML (for GUI)

---

## 📂 How to Use

1. Open the tool.
2. Optionally save a Mask host once (`Save Mask host`); it persists beside the executable, and an empty field falls back to the stock templates.
3. Paste your Original URL.
4. For one link, hit `Generate Masked URL` and copy it.
5. For one link per mailbox, open the `Batch` tab, paste recipients (one email address per line), and hit `Generate Batch`; copy a single row with its `Copy` button, or use `Copy plain list` / `Export .txt…` for a one-URL-per-line list.

---

## 💡 Future Additions

- 🔗 TinyURL/Short URL API support
- 🌐 Web version (maybe 👀)

---

## 🤝 Credits

Made with 💻 by Threadlinee  
Designed for security awareness and creative coding exploration.

---

## ☕ Support Me
If you like this project, feel free to [buy me a coffee](https://ko-fi.com/G2G114SBVV)!

[![Buy Me a Coffee](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/G2G114SBVV)
