# Viewer Unit Test

This project supports the Viewer project in multiple ways.

## Standard unit testing
Testing the features of the virtual printer(s), analyzers and drawers. Labels are drawn in memory; `Common.cs` has the helpers.

Many tests draw with the font `Triumvirate-CondensedBold.ttf` of the main repository, so they need the fork checked out as its submodule.

## Detect changes and regressions in png outputs
The images in `Data/Png` are the known good output of the tests using `GoldenImage.AssertMatches`. A test fails when a single pixel differs and saves the drawn image in the temp directory.

After an intended change of the output (or for a new test), write the images again and review them before committing:

```
BINARYKITS_UPDATE_GOLDEN_IMAGES=1 dotnet run    # PowerShell: $env:BINARYKITS_UPDATE_GOLDEN_IMAGES=1; dotnet run
```

The tests are reported as skipped while the variable is set. The images are drawn on Windows.

## Benchmarks
Performance isn't stellar yet. We can use features in Visual Studio, but other tools might be more suitable like [BenchmarkDotNet](https://github.com/dotnet/BenchmarkDotNet).

Note that a lot of time is spent inside 3rd party libraries like Skia, BarcodeLib and CodeGlyphX and Drawing.

## Todo
- [ ] Linux compatibility
- [ ] Benchmarking