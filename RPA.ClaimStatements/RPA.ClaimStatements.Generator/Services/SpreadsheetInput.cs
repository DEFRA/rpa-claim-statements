using System.IO;
using System.Text;
using ExcelDataReader;

namespace RPA.ClaimStatements.Generator.Services
{
    public static class SpreadsheetInput
    {
        static SpreadsheetInput()
        {
            // ExcelDataReader constructs its legacy fallback encoding (code page 1252) even for XLSX files.
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        // Only XML-based workbooks (.xlsx) are accepted; the reader throws for anything else.
        public static IExcelDataReader Open(Stream stream) => ExcelReaderFactory.CreateOpenXmlReader(stream);

        public static string Text(IExcelDataReader reader, int column) =>
            column < reader.FieldCount ? reader.GetValue(column)?.ToString() ?? "" : "";
    }
}
