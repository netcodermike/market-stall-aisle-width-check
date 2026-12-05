# Market Stall Aisle Width Check

Audit synthetic rectangles for intersections and measure the smallest open cross-section between rows.

![Excerpt of the sample command output](docs/demo.webp)

## Run

Install the .NET 8 SDK and run these commands from the repository root.

```sh
dotnet build --nologo -c Release
dotnet bin/Release/net8.0/App.dll sample.json
```

Each stall is an axis-aligned rectangle with ID, row, x, y, width, and depth. Use one consistent unit for all coordinates and dimensions. The x axis runs along the aisle and the y axis runs from the lower row toward the upper row.

The sweep splits the geometry at every rectangle's x edge and reports the distance between the facing edges on each span. A negative signed gap means the rows cross. Spans with only one facing row have no comparable width. Intersections require positive area, so touching edges produce zero width without being reported as an intersection. The sample uses fictional rectangles.

## Verify

After building, run `python check.py` with Python 3.11 or newer.
The checks cover the sample, edge cases, and invalid inputs.
