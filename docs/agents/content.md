# Converted content

The client reads `artifacts/content`. A conversion into a different folder does not change what the client shows.

The converter reads the original client: `<client root>` in the commands below is the `Client` folder of the reference
repo.

## After a converter change

Convert the changed kind into `artifacts/content` again:

```sh
dotnet run --project src/OpenPKO.Conversion.Cli -c Release -- --source <client root> --kinds <kind>
```

## Audio

The `audio` kind copies the music tracks (`music/*.ogg`) and the sounds (`music/sound/**/*.wav`) unchanged into
`music/`, in the original folder layout with lowercase paths. It skips a `.wav` that is not PCM, with a warning: the
original sound loader rejects it. A `.wav` whose last chunk has an odd size and no pad byte gets the pad byte: without
it, Godot reads past the end of the file. Core audio picks the loader from the file extension, so the presentation layer can
use `.wav` and `.ogg` files.

```sh
dotnet run --project src/OpenPKO.Conversion.Cli -c Release -- --source <client root> --kinds audio
```

## Map images

The minimap and the big map read the images in `maps/<name>/`, next to each map file. The `mapimage` kind bakes them
on the CPU from the converted map, the tables and the scene models. Bake them again after a conversion of the `map`,
`table` or `scene` kind:


```sh
dotnet run --project src/OpenPKO.Conversion.Cli -c Release -- --source <client root> --kinds mapimage
```


The bake is a second renderer of the terrain, water and model shaders. Each change to `Terrain.gdshader`,
`Water.gdshader`, `Model.gdshaderinc` or the values that the client gives them must also go into
`src/OpenPKO.Conversion/Pipeline/Maps/MapImageRenderer.cs`. Then bake again with `--kinds mapimage`.
