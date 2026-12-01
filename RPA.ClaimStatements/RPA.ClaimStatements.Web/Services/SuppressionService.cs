using RPA.ClaimStatements.Generator.Context;
using Microsoft.EntityFrameworkCore;
using RPA.ClaimStatements.Generator.Models.Entities.CS;
using RPA.ClaimStatements.Generator.Services;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Http;

namespace RPA.ClaimStatements.Web.Services
{
    public class SuppressionService : ISuppressionService, IDisposable
    {
        IClaimStatementsContext db;
        IFolderService folderService;
        IFileService fileService;
        string root;        
        
        public SuppressionService(IClaimStatementsContext context, IFolderService folderService, IFileService fileService)
        {
            this.db = context;
            this.folderService = folderService;
            this.fileService = fileService;
            this.root = folderService.Root();
        }

        public void BulkUpdate(string direction, string schemeYear, IFormFile bulkSource)
        {
            DataTable bulkData = BulkData(bulkSource);

            switch (direction)
            {
                case "Add":
                    BulkAdd(bulkData, schemeYear);
                    break;

                case "Remove":
                    BulkRemove(bulkData, schemeYear);
                    break;

                default:
                    break;
            }
        }

        public DataTable BulkData(IFormFile bulkSource)
        {
            string filepath = Path.Combine(root, "Uploads",Path.GetFileName(bulkSource.FileName));

            using (FileStream upload = new FileStream(filepath, FileMode.Create))
            {
                bulkSource.CopyTo(upload);
            }

            DataTable bulkTable = new DataTable("BulkSource");

            using (var stream = File.OpenRead(filepath))
            using (var reader = SpreadsheetInput.Open(stream))
            {
                if (!reader.Read())
                    throw new InvalidDataException("The suppression workbook must contain a first row.");
                for (int column = 0; column < reader.FieldCount; column++)
                {
                    if (reader.GetValue(column) != null)
                        bulkTable.Columns.Add("column" + (column + 1));
                }
                do
                {
                    DataRow rw = bulkTable.NewRow();
                    bulkTable.Rows.Add(rw);
                    for (int column = 0; column < reader.FieldCount; column++)
                        rw[column] = SpreadsheetInput.Text(reader, column);
                } while (reader.Read());
            }

            fileService.Delete(filepath);

            return bulkTable;
        }

        public void BulkAdd(DataTable bulkData, string schemeYear)
        {
            List<Suppression> outstanding = db.Suppressions.AsNoTracking().Where(x => x.SuppressionEnd == null).ToList();

            foreach (DataRow row in bulkData.Rows)
            {
                Int64 frn;

                if (Int64.TryParse(row[0].ToString().Trim(), out frn))
                {
                    if (!outstanding.Exists(x => x.FRN == frn && x.SchemeYear.ToString() == schemeYear))
                    {
                        int sy = int.Parse(schemeYear);

                        Suppression suppression = new Suppression(frn, sy);
                        suppression.Start();
                        db.Suppressions.Add(suppression);                        
                    }
                }
            }

            db.SaveChanges();
        }        

        public void BulkRemove(DataTable bulkData, string schemeYear)
        {
            List<Suppression> outstanding = db.Suppressions.Where(x => x.SuppressionEnd == null).ToList();

            foreach (Suppression suppression in outstanding)
            {
                foreach (DataRow row in bulkData.Rows)
                {
                    if (suppression.FRN.ToString() == (row[0].ToString()) && suppression.SchemeYear.ToString() == schemeYear)
                    {
                        suppression.End();
                        db.SetModified(suppression);
                    }
                }
            }

            db.SaveChanges();
        }

        private bool disposedValue = false;

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    db.Dispose();
                }

                disposedValue = true;
            }
        }

        public void Dispose()
        {
            Dispose(true);
        }
    }
}