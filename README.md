# AI QA Testing Agent

An AI-assisted QA workspace that converts software requirement documents into structured test cases using a locally running **Ollama Gemma 3:1B** model. The application provides a React dashboard, an ASP.NET Core 8 Web API, a test-case library, and Excel export.

> **Project status:** Local-development implementation. The current backend uses Windows-specific local folders and connects to Ollama at `http://localhost:11434`. Public hosting is not production-ready without the configuration and storage changes described under [Deployment status and limitations](#deployment-status-and-limitations).

## Table of contents

- [Overview](#overview)
- [Current features](#current-features)
- [How it works](#how-it-works)
- [Technology stack](#technology-stack)
- [Architecture and folder structure](#architecture-and-folder-structure)
- [Prerequisites](#prerequisites)
- [Run locally on Windows](#run-locally-on-windows)
- [Configure the frontend API URL](#configure-the-frontend-api-url)
- [API reference](#api-reference)
- [Test-case data format](#test-case-data-format)
- [Local storage and generated files](#local-storage-and-generated-files)
- [AI generation behaviour](#ai-generation-behaviour)
- [Troubleshooting](#troubleshooting)
- [Security and privacy notes](#security-and-privacy-notes)
- [Deployment status and limitations](#deployment-status-and-limitations)
- [Roadmap](#roadmap)
- [Contributing](#contributing)
- [License](#license)

## Overview

The goal of AI QA Testing Agent is to reduce repetitive manual work when preparing software test cases from requirement documents.

A user uploads a PDF, DOCX, or TXT requirements document. The backend extracts its readable text and sends the requirements to Gemma 3:1B through Ollama. The model is instructed to return structured JSON test cases. The API validates the JSON shape and stores the generated cases in a local JSON file. Users can then review, edit, delete, and export the saved test cases.

This project is intended as a learning and development project for exploring local LLM integration with a React and .NET application.

## Current features

- **Dashboard:** Displays the saved test-case count, backend connection state, and configured local model name.
- **Document upload:** Accepts PDF, DOCX, and TXT files up to 10 MB.
- **Text extraction:** Extracts text from PDF files with PdfPig, DOCX files with Open XML SDK, and TXT files with .NET file APIs.
- **AI test-case generation:** Sends extracted requirement text to the local Ollama `gemma3:1b` model.
- **Structured response:** Requests JSON-array output with fields for ID, title, description, preconditions, steps, expected result, test type, and priority.
- **Test Case Library:** Lists saved cases and supports create, edit, and delete API operations.
- **Excel export:** Downloads saved test cases as `AI_Generated_TestCases.xlsx`.
- **Health endpoint:** Provides a simple API health response.
- **Swagger:** API documentation is enabled in the ASP.NET Core Development environment.

AI-generated output must be reviewed by a tester before it is treated as an approved test artifact. A small local model can misunderstand ambiguous requirements or produce incomplete or irrelevant cases.

## How it works

1. The user selects a PDF, DOCX, or TXT requirements document in the React application.
2. React sends the document to `POST /api/Document/upload`.
3. The API validates the extension and 10 MB size limit, then saves the file using a generated GUID filename.
4. When generation is requested, the API extracts the document text.
5. The API sends the requirement text and a structured-output prompt to Ollama at `http://localhost:11434/api/generate`, using model `gemma3:1b`.
6. The API parses the model response, checks that it is a JSON array and that each item contains key fields, then appends the cases to the JSON test-case file.
7. React refreshes the Test Case Library.
8. The user can edit or delete cases and export the saved list to Excel.

## Technology stack

| Area | Technology |
|---|---|
| Frontend | React 19, JavaScript, Vite 8 |
| Backend | ASP.NET Core Web API, .NET 8, C# |
| AI runtime | Ollama |
| Local language model | Gemma 3:1B (`gemma3:1b`) |
| PDF text extraction | PdfPig |
| DOCX text extraction | DocumentFormat.OpenXml |
| Excel generation | ClosedXML |
| Data storage | Local JSON file system |
| API documentation | Swagger / Swashbuckle |
| Container build definition | Dockerfile using .NET 8 SDK/runtime images |

## Architecture and folder structure

The solution is organized into separate .NET projects and a React frontend.

```text
AI-QA-Agent/
├── Backend/
│   ├── AIQA.sln
│   ├── Dockerfile
│   ├── AIQA.API/
│   │   ├── Controllers/
│   │   │   ├── DocumentController.cs
│   │   │   ├── ExcelExportController.cs
│   │   │   ├── HealthController.cs
│   │   │   └── TestCaseController.cs
│   │   ├── Program.cs
│   │   └── AIQA.API.csproj
│   ├── AIQA.Application/
│   ├── AIQA.Core/
│   └── AIQA.Infrastructure/
├── Frontend/
│   ├── src/
│   │   ├── App.jsx
│   │   ├── App.css
│   │   ├── index.css
│   │   └── main.jsx
│   ├── package.json
│   └── vite.config.js
├── Documents/   # Local uploaded documents; excluded from Git
├── Database/    # Local testcases.json; excluded from Git
├── Reports/     # Local generated reports; excluded from Git
├── Logs/        # Local logs; excluded from Git
├── Temp/        # Local temporary files; excluded from Git
└── .gitignore
```

### Backend project responsibilities

- **AIQA.API:** ASP.NET Core host, HTTP endpoints, CORS configuration, and Swagger setup.
- **AIQA.Application:** Application-layer project reference and a place for use cases/services as the solution evolves.
- **AIQA.Core:** Core/domain project.
- **AIQA.Infrastructure:** External library dependencies and infrastructure-related project.

The currently implemented HTTP controllers contain much of the document, JSON-file, and Excel handling logic. The project boundaries exist, but the code has not yet been fully refactored into a strict Clean Architecture implementation.

## Prerequisites

Install the following on a Windows development machine:

- .NET 8 SDK
- Node.js and npm
- Git
- Ollama for local AI inference
- Gemma 3:1B model downloaded through Ollama

Check the installations in PowerShell:

```powershell
dotnet --version
node --version
npm --version
git --version
ollama --version
```

Download the local model:

```powershell
ollama pull gemma3:1b
```

Confirm that Ollama can run it:

```powershell
ollama run gemma3:1b
```

Keep Ollama running while using AI generation. The backend calls the local Ollama HTTP API at `http://localhost:11434`.

## Run locally on Windows

The current source code uses these local paths:

- Upload directory: `D:\Development\AI-QA-Agent\Documents`
- Test-case JSON file: `D:\Development\AI-QA-Agent\Database\testcases.json`

For the current implementation, clone or place the repository at `D:\Development\AI-QA-Agent`. If you use another path, update the path fields in the backend controllers before running the application.

### 1. Clone the repository

```powershell
git clone https://github.com/anuragsrgp/AI-QA-Agent.git D:\Development\AI-QA-Agent
cd D:\Development\AI-QA-Agent
```

### 2. Start the backend

Open PowerShell:

```powershell
cd D:\Development\AI-QA-Agent\Backend
dotnet restore AIQA.sln
dotnet build AIQA.sln
dotnet run --project .\AIQA.API\AIQA.API.csproj --urls "http://localhost:5000"
```

The API should listen at `http://localhost:5000`.

Health check:

```text
http://localhost:5000/health
```

Swagger UI is enabled when the ASP.NET Core environment is Development. Open:

```text
http://localhost:5000/swagger
```

### 3. Start the frontend

Open a second PowerShell window:

```powershell
cd D:\Development\AI-QA-Agent\Frontend
npm install
npm run dev
```

Vite normally serves the frontend at:

```text
http://localhost:5173
```

The default frontend API base URL is `http://localhost:5000/api`.

### 4. Generate test cases

1. Confirm Ollama is running and the `gemma3:1b` model is available.
2. Open the React frontend.
3. Navigate to **Generate Test Cases**.
4. Select a PDF, DOCX, or TXT requirements document (maximum 10 MB).
5. Start generation and wait for the API response.
6. Review the generated records in **Test Case Library**.
7. Edit or delete any incorrect cases before exporting.
8. Open **Reports & Export** to download the Excel workbook.

## Configure the frontend API URL

The frontend reads the API base URL from the Vite environment variable `VITE_API_URL`. If it is not set, it uses the local default `http://localhost:5000/api`.

For a different local API address, create `Frontend/.env.local`:

```env
VITE_API_URL=http://localhost:5000/api
```

Restart the Vite development server after changing environment variables. Do not put private API keys or server secrets in frontend environment variables: Vite variables are included in the browser bundle.

The backend CORS policy always includes `http://localhost:5173` and can also read comma-separated origins from the `AllowedOrigins` configuration value.

## API reference

Base URL for local development: `http://localhost:5000`

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/health` | Returns API health information. |
| POST | `/api/Document/upload` | Uploads a PDF, DOCX, or TXT file (multipart form field: `file`). |
| POST | `/api/Document/extract` | Extracts text from an uploaded file. Request body is the saved filename as a JSON string. |
| POST | `/api/Document/generate-test-cases` | Generates test cases from an uploaded file. Request body is the saved filename as a JSON string. |
| GET | `/api/TestCase` | Returns all saved test cases. |
| POST | `/api/TestCase` | Adds a test-case JSON object. |
| PUT | `/api/TestCase/{testCaseId}` | Replaces the matching test case. |
| DELETE | `/api/TestCase/{testCaseId}` | Deletes the matching test case. |
| GET | `/api/ExcelExport/test-cases` | Exports saved test cases as an Excel workbook. |

### Example: health response

```json
{
  "status": "Healthy",
  "application": "AI QA Testing Agent",
  "version": "1.0"
}
```

### Example: upload using PowerShell

```powershell
curl.exe -X POST "http://localhost:5000/api/Document/upload" -F "file=@D:\path\to\requirements.txt"
```

The upload response includes a generated `savedFileName`. Use that exact filename as the JSON string body for the extract or generate endpoint.

## Test-case data format

Generated and stored test cases use this JSON structure:

```json
{
  "testCaseId": "TC001",
  "title": "Verify login with valid credentials",
  "description": "Verify that a registered user can sign in.",
  "preconditions": "A registered user account exists.",
  "testSteps": [
    "Open the login page.",
    "Enter the registered email and password.",
    "Select the login action."
  ],
  "expectedResult": "The user is signed in successfully.",
  "testType": "Functional",
  "priority": "High"
}
```

This is an illustrative example of the expected shape, not a guarantee that the AI will produce this exact case for every input.

## Local storage and generated files

The current implementation uses the local file system rather than a database:

- Uploaded documents are saved under the `Documents` directory with generated GUID filenames.
- Test cases are stored in `Database\testcases.json`.
- Excel export is generated when requested and returned as a file download.
- `Documents/`, `Database/`, `Reports/`, `Logs/`, and `Temp/` are excluded from Git by the root `.gitignore`.

The application does not currently provide user accounts, authentication, per-user data isolation, or a shared cloud database. Treat this as a single-machine local-development setup.

## AI generation behaviour

The backend currently:

- Uses the Ollama model name `gemma3:1b`.
- Sends at most the first 20,000 characters of extracted requirement text to the model.
- Uses a low temperature and a JSON schema describing the required array and test-case fields.
- Checks that the response parses as a JSON array and that each item contains at least `testCaseId`, `title`, and `testSteps`.
- Appends accepted items to the existing JSON file.

These checks validate the response structure, not the factual correctness of each test case. The model may still invent details, omit edge cases, repeat IDs, or misunderstand requirements. Always compare generated cases with the source requirements and review them manually.

## Troubleshooting

### Frontend says the backend is disconnected

- Confirm the API is running at `http://localhost:5000`.
- Open `http://localhost:5000/health`.
- Check that `VITE_API_URL` is set correctly, if you created an environment file.
- Restart Vite after changing environment variables.

### AI generation cannot connect to Ollama

- Start Ollama.
- Confirm the model is installed: `ollama list`.
- Run `ollama run gemma3:1b` once to verify the model works.
- Confirm Ollama is listening at `http://localhost:11434`.
- The backend currently uses this local address directly; it is not configurable through the documented frontend setting.

### Document upload is rejected

- Use only PDF, DOCX, or TXT.
- Keep the file at or below 10 MB.
- Ensure the backend process has permission to write to the configured Documents directory.

### Test cases or Excel export are empty

- Generate or add at least one test case.
- Confirm `Database\testcases.json` exists and contains valid JSON.
- Excel export returns an error when there are no saved cases.

### Backend cannot find local folders

The current controllers use absolute Windows paths under `D:\Development\AI-QA-Agent`. Place the project at that location or update the path configuration in the controllers.

## Security and privacy notes

- Do not commit real requirement documents, resumes, generated private test data, credentials, API keys, or personal information.
- Keep private values in backend environment variables or an appropriate secret manager; never expose secrets through `VITE_*` variables.
- The current API has no authentication or authorization. Do not expose it directly to the public internet with private documents or sensitive data.
- Uploaded documents are saved locally and are not automatically deleted by the current implementation.
- The local JSON file has no multi-user isolation or concurrency protection.
- Review all AI-generated test cases before using them in a real QA process.

## Deployment status and limitations

A Dockerfile is included for building and publishing the .NET 8 API. However, **the current application is not yet ready for a public deployment**:

1. The controllers write to hard-coded Windows directories that do not exist in a typical Linux container.
2. AI generation calls `localhost:11434`; inside a hosted container this would refer to that container, not your local Ollama instance.
3. The JSON file storage is local to the running instance and is not designed for multiple public visitors.
4. The API does not currently implement authentication, rate limiting, per-user isolation, or automatic upload cleanup.
5. A public AI provider integration and server-side secret configuration have not yet been implemented.

For a safe public version, first introduce configurable storage paths, isolated temporary uploads, cleanup, request limits, rate limiting, and a hosted AI provider integration. Keep local Ollama as a separate local-development option. Free hosting and AI tiers also have usage limits and availability constraints.

## Roadmap

Planned improvements (not represented as completed features):

- Replace hard-coded file paths with configuration and environment-based settings.
- Add a provider abstraction for local Ollama and hosted AI services.
- Improve requirement grounding, traceability, and validation of generated test cases.
- Add unique ID generation and duplicate detection.
- Add upload cleanup, file-content validation, and stronger error handling.
- Add automated backend and frontend tests.
- Improve concurrency-safe storage and, if needed, a suitable persistent database.
- Add secure public deployment controls: rate limiting, isolation, quotas, and monitoring.
- Improve UI accessibility, filtering, sorting, and test-case detail views.

## Contributing

Contributions and suggestions are welcome.

1. Fork the repository.
2. Create a feature branch.
3. Make focused changes and test them locally.
4. Open a pull request with a clear description of the change.

## License

No license file is currently included in this repository. Unless a license is added, the repository's source code should not be assumed to be available for unrestricted reuse or redistribution.
