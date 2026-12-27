# MdLite

A small Markdown viewer for Windows.

## Run
Needs the .NET 10 SDK and the WebView2 Runtime (included with Windows 11).

```powershell
dotnet run -- README.md
```

## Publish
```powershell
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```
Keep the `web` folder next to `MdLite.exe`. To open .md files by double-click: right-click a file, Open with, choose `MdLite.exe`, Always.

## Keys
| Key | Action |
|---|---|
| Ctrl+O | Open |
| Ctrl+1 / 2 / 3 | Preview / Source / Split |
| Ctrl+F | Find |

## Add to Windows Explorer
```powershell
powershell -ExecutionPolicy Bypass -File .\install.ps1
```
This replaces the manual publish step. Remove with `uninstall.ps1`.
