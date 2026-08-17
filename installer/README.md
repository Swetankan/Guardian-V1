# Distribution

This folder documents how to create a portable distribution. Generated executables are intentionally excluded from source control.

```powershell
dotnet publish .\src\MT7921Guardian.UI\MT7921Guardian.UI.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

The published executable requests Administrator permission on launch. Its first elevated launch registers the `MT7921 Guardian Desktop` task to start with highest privileges after sign-in.
