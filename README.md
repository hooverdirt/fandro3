# Fandro3

Finds files, and text in files. A desktop app for Windows, macOS and Linux, built with
[Avalonia](https://avaloniaui.net) on .NET 10. It is the successor of the WinForms app
[Fandro2](https://github.com/hooverdirt/fandro2).

- **Several folders at once.** Type them with a `;` in between and Fandro suggests folders as you
  type, edit them as a list, or drop them on the box. It remembers the last 20.
- **Text or just names.** Search for text in files, or leave the text empty to list the files that
  match a mask such as `*.cs`.
- **Filters on date and size,** as many as you like. A file has to match all of them, or any of them.
- **Results while it searches.** You can stop at any moment, and keep the results of earlier searches.
- **Do something with what you find.** Open files, show them in Explorer or Finder, sort the results,
  and export them to a CSV file.

It is tried out on Windows and on a Mac. It should run on Linux too, but nobody uses it there yet.

The searching is done by a separate library, [fandro2.cli](https://github.com/hooverdirt/fandro2.cli)
(also known as FandroLib). See [The search library](#the-search-library): **the app doesn't build
without it.**

## 1. Install what you need

### Windows

1. [Git](https://git-scm.com).
2. The [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Visual Studio 2026 with the
   ".NET desktop development" workload includes it.

### Mac

.NET 10 needs macOS 14 (Sonoma) or later.

1. Git, if `git --version` doesn't work yet:
   ```
   xcode-select --install
   ```
2. The .NET 10 SDK, in one of these ways:
   - The installer from [the .NET 10 page](https://dotnet.microsoft.com/download/dotnet/10.0).
     Take **Arm64** for a Mac with Apple Silicon (M1 and later), or **x64** for an Intel one.
   - With Homebrew. Mind the `@10`, because without it you get a newer version:
     ```
     brew install --cask dotnet-sdk@10
     ```

### Both

Open a new terminal and check that the list has a version that starts with `10.0`:

```
dotnet --list-sdks
```

## 2. Get the code

The commands from here on are the same on Windows and on a Mac.

```
git clone --recurse-submodules https://github.com/hooverdirt/fandro3.git
cd fandro3
```

`--recurse-submodules` also gets the search library. Forgot it? Then `lib/fandro2.cli` is empty, and
this fills it:

```
git submodule update --init
```

## 3. Build, test and run

```
dotnet build Fandro3.slnx
dotnet test Fandro3.slnx
dotnet run --project src/Fandro.App
```

You can also open `Fandro3.slnx` in Visual Studio (Windows), Rider or Visual Studio Code (both).

The first time Fandro searches Documents, Desktop or Downloads on a Mac, macOS asks whether that is
allowed.

Avalonia sends anonymous usage data during a build. To turn that off, set the environment variable
`AVALONIA_TELEMETRY_OPTOUT` to `1`.

## 4. Get the latest changes

Always update the library as well. Git doesn't do that by itself.

```
git pull
git submodule update --init
```

## 5. Make a release

GitHub makes the releases: after pushing a version tag such as `v3.0.0`, it runs the tests, builds
Fandro3 for Windows and the Mac, and puts both in a draft release. See
[release.yml](.github/workflows/release.yml).

You can also make one yourself, in the folder of Fandro3. The result contains everything, so nobody
needs to install .NET to use it. It is in the folder `publish`, which Git ignores.

### Windows

Run this on one line:

```
dotnet publish src/Fandro.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish/win-x64
```

The app is `publish\win-x64\Fandro.exe`, about 47 MB. The `.pdb` files next to it are only for
debugging, so leave them out when you give the app to somebody.

### Mac

Do this on a Mac:

```
bash build/make-mac-app.sh
```

This makes `Fandro.app` for a Mac with Apple Silicon, in `publish/mac/zip`. Drag it to Applications.
There is also a zip file in `publish/mac`, to give to somebody else.

### Warnings after downloading

The releases aren't signed, so Windows and macOS warn people who download them:

- **Windows:** choose **More info**, and then **Run anyway**.
- **Mac:** try to open it once. Then go to **System Settings > Privacy & Security** and choose
  **Open Anyway**.

## The search library

`lib/fandro2.cli` is a **git submodule**: a complete repository of its own, inside this one.
Fandro3 doesn't contain the library's files, but remembers
**which commit** of the library it needs. That way everybody builds with the same version, until
somebody moves Fandro3 to a newer one.

### See which version you have

```
git submodule status
```

A line that starts with a space is good. `-` means that the library isn't there yet, and `+` means
that it is another version than Fandro3 asks for. For both, run `git submodule update --init`.

### Change the library

Don't do that inside `lib/fandro2.cli`. Use a separate clone, and push it to GitHub:

```
git clone https://github.com/hooverdirt/fandro2.cli.git
cd fandro2.cli
```

Make the change, then:

```
dotnet test
git add -A
git commit -m "What you changed"
git push
```

### Use the new version in Fandro3

Only after the library has been pushed to GitHub. In the folder of Fandro3:

```
git submodule update --remote lib/fandro2.cli
dotnet test Fandro3.slnx
git add lib/fandro2.cli
git commit -m "Update the search library"
git push
```

On every other computer, get the changes as in step 4.

### When something is wrong

| What you see | What to do |
|---|---|
| Errors about `FandroSearch`, or a project in `lib` that can't be found | `git submodule update --init` |
| `git status` says that `lib/fandro2.cli` has changed, but you didn't change it | `git submodule update --init`. **Don't commit it:** that would put the old library back. |
| Something was changed by accident inside `lib/fandro2.cli` | `git submodule update --init --force`. This throws those changes away. |
| `git submodule update` can't find a commit | The library wasn't pushed to GitHub yet. Do that first, on the computer where it was changed. |

## About this repository

The repository on GitHub is a copy of the `main` branch. The daily work, the issues and the reviews
are on a private server.

## License

Fandro3 is free software under the [GNU General Public License, version 2](LICENSE), like the search
library it uses.
