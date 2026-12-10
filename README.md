# AI QA Testing Agent

<p align="center">
  <strong>AI-powered test case generation from software requirements</strong><br/>
  Transform requirement documents into structured, reviewable QA test cases using a React dashboard, ASP.NET Core 8 API, and a locally hosted Gemma 3:1B model.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 8" />
  <img src="https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black" alt="React 19" />
  <img src="https://img.shields.io/badge/Ollama-Local%20AI-black?logo=ollama&logoColor=white" alt="Ollama" />
  <img src="https://img.shields.io/badge/Model-Gemma%203%3A1B-4285F4" alt="Gemma 3:1B" />
  <img src="https://img.shields.io/badge/Status-Development-orange" alt="Development status" />
</p>

<p align="center">
  <img src="docs/architecture.svg" alt="AI QA Testing Agent system architecture" width="100%" />
</p>

---

> **Project status — Local development**
>
> The current implementation is designed to run on a Windows development machine with Ollama. It is not production-ready for public hosting yet. Review [Deployment Status & Limitations](#-deployment-status--limitations) before exposing the application to the internet.

## Table of contents

- [Project overview](#-project-overview)
- [Key features](#-key-features)
- [Application workflow](#-application-workflow)
- [Technology stack](#-technology-stack)
- [System architecture](#-system-architecture)
- [Prerequisites](#-prerequisites)
- [Getting started](#-getting-started)
- [Frontend configuration](#-frontend-configuration)
- [API reference](#-api-reference)
- [Test-case data structure](#-test-case-data-structure)
- [AI generation approach](#-ai-generation-approach)
- [Storage and file handling](#-storage-and-file-handling)
- [Troubleshooting](#-troubleshooting)
- [Security and privacy](#-security-and-privacy)
- [Deployment status & limitations](#-deployment-status--limitations)
- [Planned improvements](#-planned-improvements)
- [Contributing](#-contributing)
- [License](#-license)

## 🎯 Project overview

**AI QA Testing Agent** is an AI-assisted quality assurance application designed to reduce repetitive effort in preparing software test cases from requirement documents.

Upload a supported requirement document—PDF, DOCX, or TXT—and the backend extracts its text and sends it to the locally running **Gemma 3:1B** model through **Ollama**. The model is prompted to generate structured test cases in JSON format. The application then makes those records available in a test-case library, where they can be reviewed, edited, deleted, and exported to Excel.

### What problem does it address?

Preparing test cases manually from requirement documents can be repetitive and time-consuming. This project explores how a locally hosted language model can assist QA engineers with an initial draft of test scenarios and test cases.

**Important:** AI-generated test cases are suggestions, not approved QA evidence. A tester must verify every case against the original requirements.

## ✨ Key features

| Feature | Description |
|---|---|
| **QA Dashboard** | Displays saved test-case count, backend connection status, and configured model information. |
| **Requirement Upload** | Accepts PDF, DOCX, and TXT documents up to 10 MB. |
| **Document Text Extraction** | Extracts readable text from supported document formats. |
| **AI Test-Case Generation** | Uses the local Ollama Gemma 3:1B model to draft structured test cases. |
| **Test Case Library** | Displays saved test cases and supports create, edit, and delete operations through the API. |
| **Excel Export** | Exports saved test cases into an Excel workbook. |
| **Health Check** | Provides an API endpoint to check backend availability. |
| **API Documentation** | Swagger UI is available in the ASP.NET Core Development environment. |

## 🖥️ Application UI previews

The following interface previews illustrate the main screens available in the current React application.

### 1. Dashboard
![AI QA Agent dashboard](docs/screenshots/dashboard.svg)

### 2. Requirement document upload
![Requirement document upload screen](docs/screenshots/document-upload.svg)

### 3. Test case library
![Test case library screen](docs/screenshots/test-case-library.svg)

### 4. Reports and Excel export
![Reports and Excel export screen](docs/screenshots/excel-export.svg)

> **Note:** These are illustrative UI previews created for project documentation. The test-case values shown are sample content; the live application displays data returned by the backend.

## 🔄 Application workflow

```mermaid
flowchart TD
    A[QA Engineer] --> B[React Web Application]
    B --> C[Upload PDF / DOCX / TXT]
    C --> D[ASP.NET Core 8 Web API]
    D --> E[Extract Requirement Text]
    E --> F[Ollama - Gemma 3:1B]
    F --> G[Structured JSON Response]
    G --> H[Basic JSON Validation]
    H --> I[Local JSON Test Case Storage]
    I --> J[Test Case Library]
    J --> K[Review / Edit / Delete]
    J --> L[Excel Export]
```

### Workflow explained

1. **Upload:** Select a requirement document from the React application.
2. **Process:** The API checks the supported file extension and upload size.
3. **Extract:** The backend extracts readable content from the uploaded document.
4. **Generate:** The extracted text is sent to Gemma 3:1B through the local Ollama API.
5. **Validate:** The backend checks the response format and required fields.
6. **Store:** Accepted test cases are appended to a local JSON file.
7. **Review:** The user reviews and manages the generated records in the Test Case Library.
8. **Export:** Saved test cases can be downloaded as an Excel workbook.

## 🧰 Technology stack

| Layer | Technology | Purpose |
|---|---|---|
| Frontend | React 19, JavaScript | User interface and dashboard |
| Frontend tooling | Vite 8 | Development server and build tooling |
| Backend | ASP.NET Core 8, C# | REST API and application endpoints |
| AI runtime | Ollama | Runs the language model locally |
| Language model | Gemma 3:1B | Drafts test cases from extracted text |
| PDF processing | PdfPig | PDF text extraction |
| DOCX processing | DocumentFormat.OpenXml | Word document text extraction |
| Excel generation | ClosedXML | Excel workbook creation |
| Storage | JSON and local file system | Local document and test-case storage |
| API documentation | Swagger / Swashbuckle | API exploration in Development |
| Container definition | Dockerfile | .NET 8 container build baseline |

## 🏗️ System architecture

The repository separates the frontend from the .NET backend. The backend solution contains API, Application, Core, and Infrastructure projects.

```text
AI-QA-Agent/
│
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
│   │
│   ├── AIQA.Application/
│   ├── AIQA.Core/
│   └── AIQA.Infrastructure/
│
├── Frontend/
│   ├── src/
│   │   ├── App.jsx
│   │   ├── App.css
│   │   ├── index.css
│   │   └── main.jsx
│   ├── package.json
│   └── vite.config.js
│
├── Documents/       # Local uploads (Git ignored)
├── Database/        # Local testcases.json (Git ignored)
├── Reports/         # Local reports (Git ignored)
├── Logs/            # Local logs (Git ignored)
├── Temp/            # Temporary files (Git ignored)
└── .gitignore
```

### Backend project responsibilities

- **AIQA.API:** Hosts the ASP.NET Core application, controllers, CORS configuration, and Swagger setup.
- **AIQA.Application:** Application-layer project intended for use cases and services as the solution evolves.
- **AIQA.Core:** Core/domain project.
- **AIQA.Infrastructure:** Infrastructure-related project and external library dependencies.

> **Architecture note:** The project structure establishes separate layers, but the current controllers still contain much of the document processing, JSON storage, and Excel export logic. A complete Clean Architecture separation is not yet implemented.

## 📋 Prerequisites

Install the following tools on your Windows development machine:

| Requirement | Purpose |
|---|---|
| .NET 8 SDK | Build and run the backend |
| Node.js and npm | Install and run the frontend |
| Git | Clone and manage the repository |
| Ollama | Run the local AI model |
| Gemma 3:1B | Local language model used for generation |

Verify your installations using PowerShell:

```powershell
dotnet --version
node --version
npm --version
git --version
ollama --version
```

Download Gemma 3:1B:

```powershell
ollama pull gemma3:1b
```

Verify that the model runs:

```powershell
ollama run gemma3:1b
```

Keep Ollama available while using AI generation. The backend currently calls the local Ollama API at `http://localhost:11434`.

## 🚀 Getting started

The current implementation expects the repository at:

`D:\Development\AI-QA-Agent`

The backend also uses these absolute local paths:

- Uploaded documents: `D:\Development\AI-QA-Agent\Documents`
- Test-case data: `D:\Development\AI-QA-Agent\Database\testcases.json`

If you choose another location, update the corresponding paths in the backend controllers before running the application.

### 1. Clone the repository

```powershell
git clone https://github.com/anuragsrgp/AI-QA-Agent.git D:\Development\AI-QA-Agent
cd D:\Development\AI-QA-Agent
```

### 2. Restore, build, and run the backend

Open a PowerShell terminal:

```powershell
cd D:\Development\AI-QA-Agent\Backend
dotnet restore AIQA.sln
dotnet build AIQA.sln
dotnet run --project .\AIQA.API\AIQA.API.csproj --urls "http://localhost:5000"
```

Backend address:

- API base: [http://localhost:5000](http://localhost:5000)
- Health check: [http://localhost:5000/health](http://localhost:5000/health)
- Swagger UI: [http://localhost:5000/swagger](http://localhost:5000/swagger) — available in Development environment.

### 3. Install and run the frontend

Open a **second PowerShell window**:

```powershell
cd D:\Development\AI-QA-Agent\Frontend
npm install
npm run dev
```

Open the frontend:

[http://localhost:5173](http://localhost:5173)

The default API base URL is `http://localhost:5000/api`.

### 4. Generate and review test cases

1. Ensure the backend is running.
2. Ensure Ollama is running and Gemma 3:1B is available.
3. Open the frontend and navigate to **Generate Test Cases**.
4. Upload a PDF, DOCX, or TXT requirement document (maximum 10 MB).
5. Start generation and wait for the API response.
6. Open **Test Case Library** and review the generated records.
7. Edit or delete incorrect records as required.
8. Open **Reports & Export** to download the Excel workbook.

## ⚙️ Frontend configuration

The frontend reads its API base URL from the Vite environment variable `VITE_API_URL`. If the variable is not set, it falls back to `http://localhost:5000/api`.

To configure the local API URL, create `Frontend/.env.local`:

```env
VITE_API_URL=http://localhost:5000/api
```

Restart the Vite development server after changing environment variables.

**Security:** Do not put private API keys, passwords, or server secrets in `VITE_*` variables. Vite exposes these values in the browser-side bundle.

The backend CORS policy always includes `http://localhost:5173` and can additionally read comma-separated origins from the `AllowedOrigins` configuration value.

## 🔌 API reference

Local base URL: `http://localhost:5000`

| Method | Endpoint | Description |
|---|---|---|
| `GET` | `/health` | Returns API health information. |
| `POST` | `/api/Document/upload` | Uploads a PDF, DOCX, or TXT file. Multipart form field: `file`. |
| `POST` | `/api/Document/extract` | Extracts text from an uploaded file. Body: saved filename as a JSON string. |
| `POST` | `/api/Document/generate-test-cases` | Generates test cases from an uploaded file. Body: saved filename as a JSON string. |
| `GET` | `/api/TestCase` | Returns all saved test cases. |
| `POST` | `/api/TestCase` | Adds a test-case JSON object. |
| `PUT` | `/api/TestCase/{testCaseId}` | Updates a matching test case. |
| `DELETE` | `/api/TestCase/{testCaseId}` | Deletes a matching test case. |
| `GET` | `/api/ExcelExport/test-cases` | Exports saved test cases to an Excel workbook. |

### Health response example

```json
{
  "status": "Healthy",
  "application": "AI QA Testing Agent",
  "version": "1.0"
}
```

### Upload a document using PowerShell

```powershell
curl.exe -X POST "http://localhost:5000/api/Document/upload" -F "file=@D:\path\to\requirements.txt"
```

The upload response contains a generated `savedFileName`. Pass that exact filename as the JSON string body when calling the extract or generate endpoint.

## 🧪 Test-case data structure

The following example illustrates the expected test-case JSON structure:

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

This is an illustrative example of the expected structure. Actual generated content depends on the source document and model response.

## 🤖 AI generation approach

The current implementation uses the following process:

- Model: Ollama `gemma3:1b`.
- Input: Up to the first **20,000 characters** of extracted requirement text.
- Prompting: Requests a structured JSON array with defined test-case fields.
- Parsing: Checks whether the model response is valid JSON and an array.
- Basic validation: Checks that each item contains key fields including `testCaseId`, `title`, and `testSteps`.
- Persistence: Appends accepted records to the local JSON test-case file.

### Current AI limitations

The current checks validate the **shape** of the response, not whether each test case is factually supported by the requirements. The model may:

- Misinterpret ambiguous requirements.
- Invent details that are not present in the source.
- Miss negative, boundary, or exception scenarios.
- Produce duplicate IDs or overlapping test cases.
- Return incomplete or irrelevant cases.

Always compare generated test cases with the original requirement document and review them before using them in a QA process.

## 📁 Storage and file handling

The current application uses local file-system storage; it does not require a database.

| Data | Current location / behaviour |
|---|---|
| Uploaded documents | Saved under `Documents` using generated GUID filenames. |
| Test cases | Stored in `Database\testcases.json`. |
| Excel workbook | Generated and returned as a download when requested. |
| Git exclusions | `Documents/`, `Database/`, `Reports/`, `Logs/`, and `Temp/` are excluded by the root `.gitignore`. |

There are currently no user accounts, authentication, per-user data isolation, or shared cloud storage. This storage approach is intended for local development on a single machine.

## 🛠️ Troubleshooting

<details>
<summary><strong>Frontend reports that the backend is disconnected</strong></summary>

- Confirm that the backend is running at `http://localhost:5000`.
- Open `http://localhost:5000/health`.
- Check the value of `VITE_API_URL`, if configured.
- Restart Vite after changing environment variables.
</details>

<details>
<summary><strong>AI generation cannot connect to Ollama</strong></summary>

- Start Ollama.
- Run `ollama list` and confirm that `gemma3:1b` is installed.
- Run `ollama run gemma3:1b` to verify the model.
- Confirm that Ollama is listening at `http://localhost:11434`.
- The backend currently uses this local endpoint directly.
</details>

<details>
<summary><strong>Document upload is rejected</strong></summary>

- Use PDF, DOCX, or TXT.
- Keep the document at or below 10 MB.
- Confirm that the backend process can write to the configured Documents directory.
</details>

<details>
<summary><strong>Test-case library or Excel export is empty</strong></summary>

- Generate or add at least one test case.
- Check that `Database\testcases.json` exists and contains valid JSON.
- Excel export returns an error when there are no saved cases.
</details>

<details>
<summary><strong>Backend cannot locate local folders</strong></summary>

The current controllers use absolute Windows paths under `D:\Development\AI-QA-Agent`. Place the repository at that location or update the paths in the controllers.
</details>

## 🔐 Security and privacy

Before using this project with real or sensitive documents, consider the following:

- Do not commit resumes, private requirement documents, credentials, API keys, or personal information.
- Keep server secrets in backend environment variables or a suitable secret manager.
- Never expose private secrets through frontend `VITE_*` variables.
- The current API does not implement authentication or authorization.
- Uploaded documents are stored locally and are not automatically deleted by the current implementation.
- Local JSON storage does not provide multi-user isolation or concurrency protection.
- Review all AI-generated test cases before relying on them.

**Do not expose the current development API directly to the public internet with sensitive documents or data.**

## ☁️ Deployment status & limitations

A Dockerfile is included as a .NET 8 container build baseline. However, the current application is **not yet ready for public production deployment**.

| Current limitation | Why it matters |
|---|---|
| Hard-coded Windows paths | These paths are not suitable for a typical Linux hosting container. |
| Local Ollama endpoint | In a hosted container, `localhost:11434` refers to that container, not the developer's computer. |
| Local JSON storage | It is not designed for concurrent public visitors or isolated user data. |
| No authentication or rate limiting | Public endpoints could be misused or overloaded. |
| No automatic upload cleanup | Uploaded documents can remain on disk. |
| No hosted AI provider integration | Public hosting cannot use the developer's local Ollama instance as-is. |

### Work required before public hosting

A safer public version needs configurable storage, isolated temporary processing, upload validation and cleanup, request limits, rate limiting, monitoring, and a hosted AI provider integration with server-side secret handling.

The intended direction is to keep **local Ollama** available for local development while adding a separate hosted AI option for a public deployment. Free hosting and AI services have quotas, resource limits, and availability constraints; unlimited free usage should not be assumed.

## 🗺️ Planned improvements

The following items are planned and should not be considered completed features:

- [ ] Replace hard-coded file paths with configuration-based storage.
- [ ] Introduce an AI provider abstraction for local Ollama and hosted AI services.
- [ ] Improve requirement grounding and traceability between source text and generated cases.
- [ ] Strengthen semantic validation and duplicate detection.
- [ ] Improve test-case ID generation.
- [ ] Add upload cleanup, content validation, and stronger error handling.
- [ ] Add automated backend and frontend tests.
- [ ] Improve concurrency-safe storage.
- [ ] Add public deployment safeguards: rate limiting, isolation, quotas, and monitoring.
- [ ] Improve accessibility, filtering, sorting, and test-case detail views.

## 🤝 Contributing

Suggestions, bug reports, and contributions are welcome.

1. Fork the repository.
2. Create a focused feature branch.
3. Make your changes and test them locally.
4. Open a pull request with a clear summary and relevant details.

## 📄 License

No license file is currently included in this repository. Until a license is added, do not assume the source code is available for unrestricted reuse, modification, or redistribution.

---

<p align="center">
  <strong>AI QA Testing Agent</strong><br/>
  <sub>Exploring practical AI assistance for software quality assurance.</sub>
</p>
