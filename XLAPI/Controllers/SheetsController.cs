using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System;
using System.IO;

namespace XLAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SheetsController : ControllerBase
    {
        static readonly string[] Scopes = { SheetsService.Scope.SpreadsheetsReadonly };
        static readonly string ApplicationName = "SheetsMidMan";

        private SheetsService GetSheetsService()
        {
            GoogleCredential credential;

            // 1. Try to read from Cloud Environment Variables first
            string cloudCreds = Environment.GetEnvironmentVariable("GOOGLE_CREDENTIALS");

            if (!string.IsNullOrWhiteSpace(cloudCreds))
            {
                // We are in Azure/Render! Read the raw JSON string from memory.
                credential = GoogleCredential.FromJson(cloudCreds).CreateScoped(Scopes);
            }
            else
            {
                // 2. Fallback for Local Development
                string credentialsPath = Path.Combine(Directory.GetCurrentDirectory(), ".env", "google-credentials.json");
                using (var stream = new FileStream(credentialsPath, FileMode.Open, FileAccess.Read))
                {
                    credential = GoogleCredential.FromStream(stream).CreateScoped(Scopes);
                }
            }

            return new SheetsService(new BaseClientService.Initializer()
            {
                HttpClientInitializer = credential,
                ApplicationName = ApplicationName,
            });
        }

        private string GetFirstTabName(SheetsService service, string spreadsheetId)
        {
            var spreadsheet = service.Spreadsheets.Get(spreadsheetId).Execute();
            return spreadsheet.Sheets[0].Properties.Title;
        }

        private IActionResult ProcessSheet(string spreadsheetId, string? tabName, string tableRange)
        {
            try
            {
                var service = GetSheetsService();

                string activeTab = string.IsNullOrWhiteSpace(tabName)
                                   ? GetFirstTabName(service, spreadsheetId)
                                   : tabName;

                // --- THE FIX: Dynamically build the range without a trailing exclamation mark ---
                string exactRange = string.IsNullOrWhiteSpace(tableRange) 
                                    ? $"'{activeTab}'" 
                                    : $"'{activeTab}'!{tableRange}";

                var request = service.Spreadsheets.Values.Get(spreadsheetId, exactRange);
                var response = request.Execute();
                var values = response.Values;

                if (values == null || values.Count == 0)
                    return NotFound(new { ErrorMessage = $"No data found in {activeTab} at range {tableRange}." });

                // --- 1. Find the first row with actual data (skip blank top rows) ---
                int startRow = 0;
                while (startRow < values.Count && values[startRow].All(c => string.IsNullOrWhiteSpace(c?.ToString())))
                {
                    startRow++;
                }

                if (startRow >= values.Count)
                    return NotFound(new { ErrorMessage = "The sheet is completely blank." });

                // --- 2. Find the first column with actual data (skip blank left columns) ---
                int startCol = int.MaxValue;
                for (int i = startRow; i < values.Count; i++)
                {
                    for (int j = 0; j < values[i].Count; j++)
                    {
                        if (!string.IsNullOrWhiteSpace(values[i][j]?.ToString()))
                        {
                            if (j < startCol) startCol = j;
                            break;
                        }
                    }
                }
                if (startCol == int.MaxValue) startCol = 0;

                // --- 3. Extract and sanitize headers based on crop coordinates ---
                var rawHeaders = values[startRow].Skip(startCol).Select(h => h?.ToString() ?? "").ToList();
                var headers = new List<string>();
                var headerCounts = new Dictionary<string, int>();

                for (int j = 0; j < rawHeaders.Count; j++)
                {
                    string baseKey = string.IsNullOrWhiteSpace(rawHeaders[j])
                                     ? (j == 0 ? "Name" : $"Column_{j}")
                                     : rawHeaders[j].Trim();

                    if (headerCounts.ContainsKey(baseKey))
                    {
                        headerCounts[baseKey]++;
                        headers.Add($"{baseKey}_{headerCounts[baseKey]}");
                    }
                    else
                    {
                        headerCounts[baseKey] = 0;
                        headers.Add(baseKey);
                    }
                }

                // --- 4. Map the data based on crop coordinates ---
                var formattedData = new List<Dictionary<string, string>>();

                for (int i = startRow + 1; i < values.Count; i++)
                {
                    var row = values[i];

                    // Skip if row doesn't reach the start column or the primary cell is empty
                    if (row.Count <= startCol || string.IsNullOrWhiteSpace(row[startCol]?.ToString())) continue;

                    var rowData = new Dictionary<string, string>();
                    for (int j = 0; j < headers.Count; j++)
                    {
                        int actualColIndex = startCol + j;
                        string key = headers[j];
                        string value = actualColIndex < row.Count ? row[actualColIndex]?.ToString() ?? "" : "";
                        rowData[key] = value;
                    }
                    formattedData.Add(rowData);
                }

                return Ok(new { StatusMessage = "Success", Tab = activeTab, TotalRows = formattedData.Count, Data = formattedData });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { ErrorMessage = ex.Message });
            }
        }

        [HttpGet("GetSheetStructure")]
        public IActionResult GetSheetStructure([FromQuery] string spreadsheetId = "13sSGeWdW0SN7mLkYHZQqJ1QyQ4Y8Teu0_AbC9ob9MLE")
        {
            try
            {
                var service = GetSheetsService();
                var spreadsheet = service.Spreadsheets.Get(spreadsheetId).Execute();

                var structure = spreadsheet.Sheets.Select(s => new {
                    TabName = s.Properties.Title,
                    TotalRows = s.Properties.GridProperties?.RowCount ?? 0,
                    TotalCols = s.Properties.GridProperties?.ColumnCount ?? 0
                });

                return Ok(new { Spreadsheet = spreadsheet.Properties.Title, Tabs = structure });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { ErrorMessage = ex.Message });
            }
        }

        [HttpGet("GetSheetOne")]
        public IActionResult GetSheetOne([FromQuery] string? tabName = null)
        {
            string spreadsheetId = "13sSGeWdW0SN7mLkYHZQqJ1QyQ4Y8Teu0_AbC9ob9MLE";

            string activeTab = string.IsNullOrWhiteSpace(tabName) ? "Emkay" : tabName;

            var tabCheatSheet = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Emkay", "A3:Z18" },
                { "MARCH WEEK 1", "B1:Z" },
                { "MARCH WEEK 2", "B1:Z" },
                { "TRAINER WORK TRACKER (3)", "A1:Z" },
                { "February Work Tracker (2)", "B1:Z" }
            };

            string exactRange = tabCheatSheet.ContainsKey(activeTab)
                                ? tabCheatSheet[activeTab]
                                : "A1:Z";

            return ProcessSheet(spreadsheetId, activeTab, exactRange);
        }

        [HttpGet("GetSheetTwo")]
        public IActionResult GetSheetTwo([FromQuery] string? tabName = null, [FromQuery] string tableRange = null)
        {
            return ProcessSheet("15fhm0ZfD8JdThkI9qa2aIHheVVrYG70YM7RSt22xnN0", tabName, tableRange);
        }

        [HttpGet("GetSheetThree")]
        public IActionResult GetSheetThree([FromQuery] string tabName = null, [FromQuery] string tableRange = null)
        {
            return ProcessSheet("1zL7hSA2PsGCF_DYSVu8vVgoFKA8PCxM0Xvtemu3FWEs", tabName, tableRange);
        }
    }
}
