// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using Microsoft.Win32;

namespace FundamentalScreener.Presentation.Services;

public sealed class FileSaveDialogService : IFileSaveDialogService
{
    public string? ShowCsvSaveDialog(string defaultFileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export Fundamental Screening Report",
            Filter = "CSV Files (*.csv)|*.csv|All Files (*.*)|*.*",
            DefaultExt = ".csv",
            FileName = defaultFileName
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
