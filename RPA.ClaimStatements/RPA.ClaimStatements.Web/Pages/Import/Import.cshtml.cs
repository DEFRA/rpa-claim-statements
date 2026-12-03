using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RPA.ClaimStatements.Generator.Components.PumpingStation;
using RPA.ClaimStatements.Generator.Services;

namespace RPA.ClaimStatements.Web.Pages.Import
{
    [IgnoreAntiforgeryToken]
    [Authorize(Roles = "Claim Statement Generator: Trigger Generation")]
    public class ImportModel : OperatorPageModel
    {
        private readonly IPumpingStation pumpingStation;
        private readonly IRunLock runLock;

        public ImportModel(IPumpingStation pumpingStation, IRunLock runLock)
        {
            this.pumpingStation = pumpingStation;
            this.runLock = runLock;
        }

        public IActionResult OnPost() => OnGet();

        public override IActionResult OnGet()
        {
            try
            {
                using (runLock.Acquire())
                {
                    pumpingStation.Activate();
                }
                TempData["Message"] = "Import run complete";
            }
            catch (RunInProgressException busy)
            {
                TempData["Message"] = busy.Message;
            }
            return RedirectToPage("/Home/Index");
        }
    }
}
