# DataLens Desktop

**Explore a spreadsheet offline, check data quality and compare prediction models in one Windows app.** DataLens reads CSV, TSV and Excel workbooks. It runs locally in C# and WPF, with no browser, account or Python installation required.

[**Download for Windows**](https://github.com/saminshakibaee/DataLens/releases/download/v1.1.0/DataLens-Windows-v1.1.0.zip) · [Release notes](https://github.com/saminshakibaee/DataLens/releases/tag/v1.1.0) · [راهنمای فارسی](docs/README.fa.md) · [Technical guide](docs/technical-guide.md) · [Sample data](examples/retail_orders.csv)

![DataLens showing monthly sales, channel counts and data quality on 1,300 fictional orders](docs/images/overview.png)

## Get started

1. Extract the Windows bundle, or [build from source](#build-and-test). Use Windows 10 or 11 with .NET Framework 4.8. The portable executable is unsigned, so Windows may display a publisher warning.
2. Double-click **DataLens.exe**. The built-in retail dataset opens automatically. Choose **Open file** or press **Ctrl+O** to analyze your own file. For an Excel workbook, select a worksheet.
3. Select **Export report** to save an Excel workbook with column statistics, correlations and any model results. Use **Clean data** to preview changes and save a separate CSV.

## Explore the sample

The [synthetic orders](examples/generate_retail_orders.py) include 12 duplicate rows, 252 missing cells and 43 values flagged by the interquartile range rule. Inspect **Revenue** in **Columns** before removing large orders. An outlier can be a valid sale.

| Workspace | What to try |
| --- | --- |
| [Columns](docs/images/columns.png) | Check missing values, quartiles and flagged records. |
| [Explore](docs/images/explore.png) | Plot a histogram, compare two variables or chart monthly totals. |
| [Correlations](docs/images/correlations.png) | Inspect Pearson coefficients and hover over a cell to see the number of complete pairs. |
| [Model lab](docs/images/model-lab.png) | Compare a constant baseline, ridge and a randomized forest. |
| [Clean data](docs/images/clean-data.png) | Fill gaps, cap extreme values and remove duplicates. Compare counts before saving. |

### Can order details predict revenue?

Select **Revenue** as the target and use **Channel**, **Region**, **Product**, **Units** and **Discount**. Click **Compare models**. These five inputs are available at purchase time. DataLens removes 12 duplicates before splitting the sample into 1,030 training rows and 258 test rows.

| Model | MAE ↓ | RMSE ↓ |
| --- | ---: | ---: |
| Ridge regression | 22.583 | 38.113 |
| Randomized forest | 26.858 | 40.777 |
| Constant baseline (training mean) | 89.233 | 105.090 |

![Model comparison and permutation importance for the retail example](docs/images/model-lab.png)

Shuffling **Units** increased the ridge model's mean absolute error by about 87 revenue units. The sample generator uses quantity to calculate revenue, so this is a useful check of the analysis. The results describe one synthetic dataset and one holdout split.

## Using your own data

- Use a header row and UTF-8 for CSV or TSV. Excel input must be an unencrypted `.xlsx` file. Persian and Arabic digits are supported.
- The input limit is 10 MiB, 50,000 rows, 100 columns and 500,000 cells. Model comparisons require 30–10,000 labeled rows after deduplication.
- For classification, choose a target with 2–12 classes, each with at least five observations. Remove identifiers and features that depend on the outcome. Repeated subjects and time series require a different evaluation strategy.
- Data stays on your device. Check reports before sharing because they contain original column names and the file name.

## Build and test

Open PowerShell 7 at the project root on a 64-bit Windows machine with .NET Framework 4.8. The build uses the Windows C# compiler, embeds the sample data and generates the application icon. It requires no package downloads.

```powershell
.\build.ps1 -RunTests
.\dist\DataLens.exe
```

Omit `-RunTests` to build only the app. The test runner checks the analytics engine, Excel round trips, worksheet selection, six WPF views and CSV export. Test output is written to `dist/checks/`.

[Technical guide](docs/technical-guide.md#verify-the-build) · [Contributing](CONTRIBUTING.md) · [Changelog](CHANGELOG.md)

## Project structure

| Location | Purpose |
| --- | --- |
| [src/DataLens/Analysis](src/DataLens/Analysis/) | Type inference, descriptive statistics, correlation and cleaning |
| [src/DataLens/IO](src/DataLens/IO/) | Delimited text and Excel import and export |
| [src/DataLens/Modeling](src/DataLens/Modeling/) | Model comparison, metrics and permutation importance |
| [src/DataLens/UI](src/DataLens/UI/) | WPF views, charts and shared styles |
| [tests](tests/) | Smoke tests and a synthetic two-sheet workbook |
| [examples](examples/) | Synthetic retail data and its optional generator |
| [docs](docs/) | English and Persian guides and screenshots |
| [build.ps1](build.ps1) · [CI](.github/workflows/desktop.yml) | Local build and automated Windows checks |
