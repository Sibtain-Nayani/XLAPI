using Azure.Identity;
using Microsoft.Graph;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Text.Json;
using System.Threading.Tasks;

namespace XLAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SheetsController : ControllerBase
    {
        private GraphServiceClient GetGraphClient()
        {
            string tenantId = Environment.GetEnvironmentVariable("MS_TENANT_ID");
            string clientId = Environment.GetEnvironmentVariable("MS_CLIENT_ID");
            string clientSecret = Environment.GetEnvironmentVariable("MS_CLIENT_SECRET");

            var credential = new ClientSecretCredential(tenantId, clientId, clientSecret);
            return new GraphServiceClient(credential);
        }

        private async Task<string> GetFirstTabName(GraphServiceClient client, string driveId, string itemId)
        {
            var worksheets = await client.Drives[driveId].Items[itemId].Workbook.Worksheets.GetAsync();
            return worksheets.Value.First().Name;
        }

        private async Task<IActionResult> ProcessSheet(string driveId, string itemId, string? tabName, string tableRange)
        {
            try
            {
                var client = GetGraphClient();

                string activeTab = string.IsNullOrWhiteSpace(tabName)
                                   ? await GetFirstTabName(client, driveId, itemId)
                                   : tabName;

                Microsoft.Graph.Models.WorkbookRange rangeResult;

                if (string.IsNullOrWhiteSpace(tableRange))
                {
                    rangeResult = await client.Drives[driveId].Items[itemId].Workbook.Worksheets[activeTab]
                                        .UsedRange()
                                        .GetAsync();
                }
                else
                {
                    rangeResult = await client.Drives[driveId].Items[itemId].Workbook.Worksheets[activeTab]
                                        .RangeWithAddress(tableRange)
                                        .GetAsync();
                }

                var jsonString = JsonSerializer.Serialize(rangeResult.Text);
                var values = JsonSerializer.Deserialize<List<List<string>>>(jsonString);

                if (values == null || values.Count == 0)
                    return NotFound(new { ErrorMessage = $"No data found in {activeTab}." });

                int startRow = 0;
                while (startRow < values.Count && values[startRow].All(c => string.IsNullOrWhiteSpace(c)))
                {
                    startRow++;
                }

                if (startRow >= values.Count)
                    return NotFound(new { ErrorMessage = "The sheet is completely blank." });

                int startCol = int.MaxValue;
                int rowsToScan = Math.Min(5, values.Count - startRow);
                for (int i = startRow; i < startRow + rowsToScan; i++)
                {
                    for (int j = 0; j < values[i].Count; j++)
                    {
                        if (!string.IsNullOrWhiteSpace(values[i][j]))
                        {
                            if (j < startCol) startCol = j;
                            break;
                        }
                    }
                }
                if (startCol == int.MaxValue) startCol = 0;

                var rawHeaders = values[startRow].Skip(startCol).ToList();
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

                var formattedData = new List<Dictionary<string, string>>();

                for (int i = startRow + 1; i < values.Count; i++)
                {
                    var row = values[i];

                    bool hasData = false;
                    for (int j = startCol; j < row.Count; j++)
                    {
                        if (!string.IsNullOrWhiteSpace(row[j]))
                        {
                            hasData = true;
                            break;
                        }
                    }

                    if (!hasData) continue;

                    var rowData = new Dictionary<string, string>();
                    for (int j = 0; j < headers.Count; j++)
                    {
                        int actualColIndex = startCol + j;
                        string key = headers[j];
                        string value = actualColIndex < row.Count ? row[actualColIndex] ?? "" : "";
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
        public async Task<IActionResult> GetSheetStructure([FromQuery] string driveId = "YOUR_DRIVE_ID", [FromQuery] string itemId = "YOUR_ITEM_ID")
        {
            try
            {
                var client = GetGraphClient();
                var worksheets = await client.Drives[driveId].Items[itemId].Workbook.Worksheets.GetAsync();

                var structure = worksheets.Value.Select(s => new {
                    TabName = s.Name,
                    Visibility = s.Visibility
                });

                return Ok(new { Tabs = structure });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { ErrorMessage = ex.Message });
            }
        }

        [HttpGet("GetSheetOne")]
        public async Task<IActionResult> GetSheetOne([FromQuery] string? tabName = null)
        {
            string driveId = "YOUR_DRIVE_ID";
            string itemId = "YOUR_ITEM_ID_1";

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
                                : "";

            return await ProcessSheet(driveId, itemId, activeTab, exactRange);
        }

        [HttpGet("GetSheetTwo")]
        public async Task<IActionResult> GetSheetTwo([FromQuery] string? tabName = null, [FromQuery] string tableRange = null)
        {
            return await ProcessSheet("YOUR_DRIVE_ID", "YOUR_ITEM_ID_2", tabName, tableRange);
        }

        [HttpGet("GetSheetThree")]
        public async Task<IActionResult> GetSheetThree([FromQuery] string tabName = null, [FromQuery] string tableRange = null)
        {
            return await ProcessSheet("YOUR_DRIVE_ID", "YOUR_ITEM_ID_3", tabName, tableRange);
        }
    }
}