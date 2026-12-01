using System;
using System.Globalization;
using System.IO;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

namespace RPA.ClaimStatements.TestSupport
{
    // Shared only by the two spreadsheet test projects; no production workbook writer.
    internal static class SpreadsheetFixture
    {
        public static byte[] Create(params object[][][] sheets)
        {
            using var stream = new MemoryStream();
            using (var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
            {
                var workbook = document.AddWorkbookPart();
                workbook.Workbook = new Workbook(new Sheets());
                for (int index = 0; index < sheets.Length; index++)
                {
                    var part = workbook.AddNewPart<WorksheetPart>();
                    var data = new SheetData();
                    part.Worksheet = new Worksheet(data);
                    for (int row = 0; row < sheets[index].Length; row++)
                    {
                        var output = new Row { RowIndex = (uint)row + 1 };
                        data.Append(output);
                        for (int column = 0; column < sheets[index][row].Length; column++)
                        {
                            object value = sheets[index][row][column];
                            if (value == null) continue;
                            string name = "";
                            for (int n = column + 1; n > 0; n = (n - 1) / 26)
                                name = (char)('A' + (n - 1) % 26) + name;
                            var cell = new Cell { CellReference = name + (row + 1) };
                            if (value is string text)
                            {
                                cell.DataType = CellValues.InlineString;
                                cell.InlineString = new InlineString(new Text(text) { Space = SpaceProcessingModeValues.Preserve });
                            }
                            else
                            {
                                cell.DataType = CellValues.Number;
                                cell.CellValue = new CellValue(Convert.ToString(value, CultureInfo.InvariantCulture));
                            }
                            output.Append(cell);
                        }
                    }
                    part.Worksheet.Save();
                    workbook.Workbook.GetFirstChild<Sheets>().Append(new Sheet
                    {
                        Id = workbook.GetIdOfPart(part), SheetId = (uint)index + 1, Name = "Sheet" + (index + 1)
                    });
                }
                workbook.Workbook.Save();
            }
            return stream.ToArray();
        }
    }
}
