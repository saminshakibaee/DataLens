# DataLens Desktop technical guide

[Project overview](../README.md) · [Persian guide](README.fa.md)

A portable Windows application for exploratory data analysis. Built in C# with WPF. The sample dataset, icon, statistics and ML engine are embedded in a single executable. No web server, browser, Python installation or internet connection is needed to run it.

## Start

Double-click **DataLens.exe** on a Windows 10 or 11 PC with .NET Framework 4.8. The app opens a fictional store with 1,300 orders. Press **Ctrl+O** or drag a file onto the window. Choose a sheet for multi-sheet workbooks.

- **Overview** shows duplicate records, missing cells and outliers. Change the metric and category using the dropdowns.
- **Columns** shows sample standard deviation, linearly interpolated quartiles and the first 100 flagged row numbers. Values outside Q1 − 1.5 × IQR to Q3 + 1.5 × IQR are flagged.
- **Explore** offers top counts, histograms, scatter plots with up to 2,000 systematically sampled points and monthly sums or means for up to 60 observed months.
- **Correlations** shows pairwise Pearson coefficients on the first 20 numeric columns. Hover to inspect complete pair counts.
- **Model lab** compares a constant model, ridge and 24 randomized trees. Try Revenue for regression or Returned for classification. Select only predictors available when the outcome would be predicted.
- **Clean data** fills or drops missing values, caps or drops outliers and removes duplicates in that order. Save a separate CSV to keep the result. Review genuine extreme values before removal.
- **Export report** saves an Excel workbook containing overview statistics, column summaries, correlations and the last model run when available. It describes the original input. Reopen a cleaned copy to analyze it separately.

## Input and modeling limits

Use UTF-8 CSV/TSV or unencrypted .xlsx. The first nonblank row contains headings. Whitespace-only cells and uncached formulas are missing. Formula evaluation, legacy .xls, styles and macros are unsupported. Use ISO dates, plain numbers and decimal points. Persian and Arabic digits are accepted. Maximum size is 10 MiB, 50,000 records, 100 columns and 500,000 cells. Each Excel XML part is limited to 32 MiB.

Type detection is heuristic. Rows with missing targets and exact duplicate records are removed before a seeded 80/20 split. Classification is stratified. Each class needs at least five samples. Use 30–10,000 labeled rows, 2–12 classes for classification, up to 20 predictors and 80 encoded dimensions. Numeric imputation, scaling and categorical levels are fitted on training records. Categorical inputs with more than 16 training levels and constant inputs are skipped. A non-numeric holdout value in a feature inferred as numeric is imputed with the training median.

Rankings use accuracy or MAE. Macro F1 and RMSE provide additional context. Grouped feature importance reports the mean deterioration from five holdout shuffles per original column for the highest-ranked learned model. One split is exploratory. For time series or repeated subjects, use an appropriate separate evaluation. Avoid preprocessing the full dataset before evaluating a model.

The application processes data locally. Saving a report can expose field names. Check exports before sharing them. The Windows executable is unsigned.

## Build from the project root

Use PowerShell 7 on 64-bit Windows with .NET Framework 4.8. The script runs the framework C# compiler and embeds the WPF styles, icon and sample CSV. Only the executable is needed at runtime.

```powershell
.\build.ps1
.\dist\DataLens.exe
```

The optional [sample generator](../examples/generate_retail_orders.py) uses Python 3 and the standard library. The build uses the [checked-in CSV](../examples/retail_orders.csv), so Python is not a build dependency.

## Verify the build

```powershell
.\build.ps1 -RunTests
```

The build produces `dist/DataLens.exe`. The test switch also compiles a separate test runner and starts it in a hidden window. The production executable does not include the test source.

The runner writes `checks.txt`, a sample `report.xlsx`, a `cleaned.csv` and six named PNGs under `dist/checks/`. It verifies missing data, IQR capping, positive and negative input cases, correlations, classification, regression, feature importance, sheet selection and rendering. The [Excel fixture](../tests/fixtures/persian_sales.xlsx) contains only fictional data.

Use `-Destination` to choose a different build directory. Use a disposable directory because generated files with the same names are overwritten. To update the documentation screenshots, review the six PNGs before copying them into `docs/images/`.
