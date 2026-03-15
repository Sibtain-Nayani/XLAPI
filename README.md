# XLAPI (Spreadsheet Middleware API)

XLAPI acts as a secure middleware layer to extract, clean, and format data from unstructured, human-entered Google Sheets into consistent, flat JSON objects. 

---

## 🌐 Live API Testing (For Supervisors)
The API is currently hosted live on Render. You can test the endpoints directly in your browser or via Postman.

**Base Live URL:** `https://xlapi-tx81.onrender.com/`

### Quick Start Test Links:
1. **View Spreadsheet Structure:** [GetSheetStructure](https://xlapi-tx81.onrender.com/api/Sheets/GetSheetStructure)
   * *Use this to see all available tab names and data bounds.*
> https://xlapi-tx81.onrender.com/api/Sheets/GetSheetStructure
2. **View Sheet:** [GetSheetOne](https://xlapi-tx81.onrender.com/api/Sheets/GetSheetOne)  - Shows the default Sheet for the spreadsheet.
> For Spreadsheet two or three replace 'One' in https://xlapi-tx81.onrender.com/api/Sheets/GetSheetOne  with the required number i.e https://xlapi-tx81.onrender.com/api/Sheets/GetSheetTwo
3. **Query For indiviual Tab Data in a spreadsheet:** [March Week 1](https://xlapi-tx81.onrender.com/api/Sheets/GetSheetOne?tabName=March%20Week%201)

> https://xlapi-tx81.onrender.com/api/Sheets/GetSheetOne?tabName=March%20Week%201&tableRange=A1:Z replace tabName with required tab name. 
 **Parameters:**
* `tabName` (Optional): The name of the tab (e.g., `MARCH WEEK 2`). Spaces must be encoded as `%20`.
* `tableRange` (Optional for sheets 2 & 3): Specific A1 notation if auto-cropping needs to be overridden.
### **Note:** As this is hosted on a free tier, the server may "sleep" after inactivity. If the link takes ~30 seconds to load initially, please wait for it to wake up.

---

## ✨ Intelligent Processing Features
Unlike standard sheet parsers, XLAPI is designed for "dirty" human-entered data:
* **Auto-Cropping:** Automatically detects where the table actually starts, ignoring empty rows and columns on the left/top.
* **Duplicate Header Resolution:** If a sheet has multiple columns named "WORK TRACKER" (common in weekly logs), XLAPI automatically appends indices (e.g., `WORK TRACKER_1`, `WORK TRACKER_2`) to prevent data overwriting.
* **Dynamic Routing:** Requests are handled via URL parameters, allowing for tab switching without code changes.

---

## 📡 API Endpoints

### 1. Discovery Endpoint
#### `GET /api/Sheets/GetSheetStructure`
Retrieves a map of the spreadsheet including tab names, row counts, and column counts.

### 2. Data Endpoints
#### `GET /api/Sheets/GetSheetOne` (SPREADSHEET 1)
#### `GET /api/Sheets/GetSheetTwo` (SPREADSHEET 2)
#### `GET /api/Sheets/GetSheetThree` (SPREADSHEET 3)

**Parameters:**
* `tabName` (Optional): The name of the tab (e.g., `MARCH WEEK 2`). Spaces must be encoded as `%20`.
* `tableRange` (Optional for sheets 2 & 3): Specific A1 notation if auto-cropping needs to be overridden.

---

## 🚀 Local Setup & Installation (For Developers)

If you wish to run the solution locally in Visual Studio:

1. Clone the repository.
2. In the `XLAPI/XLAPI/` project directory, create a folder named `.env`.
3. Place the `google-credentials.json` file inside the `.env` folder.
4. Open `XLAPI.sln` and run the project.

---

## ⚠️ Error Handling
* `200 OK`: Data successfully formatted.
* `404 Not Found`: Tab name is incorrect or the range is empty.
* `500 Internal Error`: Authentication failure or Google API connection issues.