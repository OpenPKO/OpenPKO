# Build OpenPKO from source

Run all commands from the root of the repo, unless a step says otherwise.

## What you need

- [Git](https://git-scm.com/downloads)
- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- If you use Visual Studio: Visual Studio 2026. Older versions do not support .NET 11.
- [Godot 4.8](https://godotengine.org/download/archive/4.8-stable/), the .NET version.
- The files of an original game client, to convert into content for OpenPKO

The client must have its text tables, the
`.txt` files in `scripts/table`. The converter cannot read the binary `.bin` tables.

Clone the repo:

```sh
git clone https://github.com/OpenPKO/OpenPKO.git
cd OpenPKO
```

## Convert the content

Run the converter. Replace `<client folder>` with the folder that contains `model`, `map`, and `scripts`:

```sh
dotnet run --project src/OpenPKO.Conversion.Cli -c Release -- --source "<client folder>"
```

The converter writes to `artifacts/content`, where a client that runs from source looks for it. Git ignores this folder.

The summary at the end counts the files that failed. Some failures are normal.

The converted format can change between versions. If content is missing or wrong after you pull new commits, delete
`artifacts/content` and convert again.

## Run the client

In these commands, replace `<godot>` with the path of your Godot executable.

1. Build the C# code. Godot needs it before it opens the project for the first time.

   ```sh
   dotnet build src/OpenPKO.Client/OpenPKO.Client.csproj
   ```

2. Import the project files:

   ```sh
   <godot> --headless --path src/OpenPKO.Client --import
   ```

3. Start the client:

   ```sh
   <godot> --path src/OpenPKO.Client
   ```

To work in the Godot editor, run `<godot> --editor --path src/OpenPKO.Client`. Press **F5** to start the client.

## Run the tests

Most tests need neither Godot nor game content. CI runs the same set:

```sh
dotnet test tests.slnf
```

The engine tests run inside Godot. Before you run them, convert the content and set the environment variable `GODOT_BIN`
to the path of the Godot executable.

```sh
dotnet test tests/OpenPKO.Client.EngineTests
```
