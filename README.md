# XLAPI (Spreadsheet Middleware API)

XLAPI acts as a secure middleware layer to extract, clean, and format data from unstructured, human-entered Google Sheets into consistent, flat JSON objects. 

It features dynamic routing, automatic data cropping (ignoring empty bounding rows/columns), and intelligent duplicate header resolution.

## 🚀 Local Setup & Installation

If you are pulling this repository to test locally, you must configure the Google Service Account credentials:

1. Clone the repository and open the solution in Visual Studio.
2. At the root of the project directory, create a folder named `.env`.
3. Place the provided Google Service Account key inside the `.env` folder and name it `google-credentials.json`.
   *(Note: This file is ignored by Git for security purposes).*
4. Run the project. The API will launch on your localhost (e.g., `https://localhost:7102`).

---

## 📡 API Endpoints

### 1. Discovery Endpoint
#### `GET /api/Sheets/GetSheetStructure`
Retrieves the metadata and structural layout of the main spreadsheet. Use this to discover available tab names and their data bounds before making queries.

**Example Response:**
```json
{
  "spreadsheet": "Work Tracker 2026",
  "tabs": [
    {
      "tabName": "Emkay",
      "totalRows": 1000,
      "totalCols": 26
    },
    {
      "tabName": "MARCH WEEK 1",
      "totalRows": 1000,
      "totalCols": 26
    }
  ]
}
```

### 2. Data Endpoints
Extracts structured JSON data from specific spreadsheets.

#### `GET /api/Sheets/GetSheetOne` (Main Tracker)
#### `GET /api/Sheets/GetSheetTwo` (Secondary Tracker)
#### `GET /api/Sheets/GetSheetThree` (Tertiary Tracker)

**Parameters:**
* `tabName` (Optional): The exact name of the tab to pull data from (e.g., `MARCH WEEK 1`). **Must be URL encoded** (spaces become `%20`). If left blank, the API dynamically defaults to the first available tab.
* `tableRange` (Optional for endpoints 2 & 3): The A1 notation range to scan.

**Intelligent Processing Features:**
* **Auto-Cropping:** XLAPI automatically detects and removes empty boundary columns and rows before parsing.
* **Duplicate Handling:** Time-series sheets often repeat headers (e.g., `WORK TRACKER`, `WORK TRACKER`). The API automatically appends a numeric index to duplicates (e.g., `WORK TRACKER_1`) to preserve flat JSON integrity.

**Example Request:**
`GET /api/Sheets/GetSheetOne?tabName=MARCH%20WEEK%201`

**Example Response:**
```json
{
  "statusMessage": "Success",
  "tab": "MARCH WEEK 1",
  "totalRows": 25,
  "data": [
    {
      "Name": "Arvind",
      "3-Mar-25": "Nuvama VAPT points",
      "WORK TRACKER": "Check Trainees task...",
      "STATUS": "DONE",
      "4-Mar-25": "Nuvama VAPT Client UAT",
      "WORK TRACKER_1": "Client call...",
      "STATUS_1": "PENDING"
    }
  ]
}
```

---

## ⚠️ Error Handling
The API utilizes standard HTTP status codes:

* `200 OK`: Data successfully retrieved and formatted.
* `404 Not Found`: The requested tab does not exist, or the sheet is completely devoid of data.
* `500 Internal Server Error`: Application-level exceptions or Google API authentication failures.