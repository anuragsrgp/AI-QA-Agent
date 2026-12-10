import { useEffect, useRef, useState } from "react";
import "./App.css";

const API_URL = import.meta.env.VITE_API_URL || "http://localhost:5000/api";

function App() {
  const [activePage, setActivePage] = useState("Dashboard");
  const [testCases, setTestCases] = useState([]);
  const [apiStatus, setApiStatus] = useState("Checking...");
  const [loading, setLoading] = useState(false);
  const [message, setMessage] = useState("");
  const [selectedFile, setSelectedFile] = useState(null);
  const [uploadedFileName, setUploadedFileName] = useState("");
  const [generating, setGenerating] = useState(false);
  const [uploading, setUploading] = useState(false);
  const [editingCase, setEditingCase] = useState(null);
  const fileInputRef = useRef(null);

  const menu = [
    { name: "Dashboard", icon: "â–¦" },
    { name: "Generate Test Cases", icon: "âœ¦" },
    { name: "Test Case Library", icon: "â–¤" },
    { name: "Reports & Export", icon: "â‡©" }
  ];

  useEffect(() => {
    loadTestCases();
  }, []);

  async function loadTestCases() {
    try {
      setLoading(true);

      const response = await fetch(`${API_URL}/TestCase`);

      if (!response.ok) {
        throw new Error("Could not connect to backend.");
      }

      const data = await response.json();

      if (!Array.isArray(data)) {
        throw new Error("Invalid response received from backend.");
      }

      setTestCases(data);
      setApiStatus("Connected");
    } catch (error) {
      console.error(error);
      setApiStatus("Disconnected");
      setMessage("Backend connection failed. Please start the .NET API.");
    } finally {
      setLoading(false);
    }
  }

  function handleFileChange(event) {
    const file = event.target.files?.[0];

    if (!file) return;

    const allowedExtensions = [".pdf", ".docx", ".txt"];
    const extension = file.name.substring(file.name.lastIndexOf(".")).toLowerCase();

    if (!allowedExtensions.includes(extension)) {
      setMessage("Please select a PDF, DOCX or TXT file.");
      event.target.value = "";
      setSelectedFile(null);
      return;
    }

    if (file.size > 10 * 1024 * 1024) {
      setMessage("File size must be 10 MB or less.");
      event.target.value = "";
      setSelectedFile(null);
      return;
    }

    setSelectedFile(file);
    setUploadedFileName("");
    setMessage("");
  }

  async function uploadDocument() {
    if (!selectedFile) {
      setMessage("Please select a document first.");
      return null;
    }

    try {
      setUploading(true);
      setMessage("Uploading document...");

      const formData = new FormData();
      formData.append("file", selectedFile);

      const response = await fetch(`${API_URL}/Document/upload`, {
        method: "POST",
        body: formData
      });

      const result = await response.json();

      if (!response.ok) {
        throw new Error(result.message || "Document upload failed.");
      }

      // Supports the filename property returned by the current API.
      const savedName =
        result.fileName ||
        result.savedFileName ||
        result.filename;

      if (!savedName) {
        throw new Error(
          "Upload succeeded, but the API response did not contain the saved filename."
        );
      }

      setUploadedFileName(savedName);
      setMessage("Document uploaded successfully.");

      return savedName;
    } catch (error) {
      setMessage(error.message);
      return null;
    } finally {
      setUploading(false);
    }
  }

  async function generateTestCases() {
    if (!selectedFile && !uploadedFileName) {
      setMessage("Please select a document first.");
      return;
    }

    try {
      setGenerating(true);
      setMessage("Preparing document...");

      let savedFileName = uploadedFileName;

      if (!savedFileName) {
        savedFileName = await uploadDocument();
      }

      if (!savedFileName) return;

      setMessage("Gemma AI is generating test cases. Please wait...");

      const response = await fetch(
        `${API_URL}/Document/generate-test-cases`,
        {
          method: "POST",
          headers: {
            "Content-Type": "application/json"
          },
          body: JSON.stringify(savedFileName)
        }
      );

      const result = await response.json();

      if (!response.ok) {
        throw new Error(
          result.message || "Test case generation failed."
        );
      }

      const generatedCases = result.generatedTestCases;

      if (!Array.isArray(generatedCases)) {
        throw new Error("The API did not return a test case list.");
      }

      setTestCases((previous) => [
        ...previous,
        ...generatedCases
      ]);

      setMessage(
        `Successfully generated ${generatedCases.length} test cases.`
      );

      setSelectedFile(null);
      setUploadedFileName("");

      if (fileInputRef.current) {
        fileInputRef.current.value = "";
      }

      setActivePage("Test Case Library");
      await loadTestCases();
    } catch (error) {
      console.error(error);
      setMessage(error.message);
    } finally {
      setGenerating(false);
    }
  }

  async function deleteTestCase(testCaseId) {
    if (!window.confirm("Are you sure you want to delete this test case?")) {
      return;
    }

    try {
      const response = await fetch(
        `${API_URL}/TestCase/${encodeURIComponent(testCaseId)}`,
        { method: "DELETE" }
      );

      if (!response.ok) {
        throw new Error("Could not delete this test case.");
      }

      setMessage("Test case deleted successfully.");
      await loadTestCases();
    } catch (error) {
      setMessage(error.message);
    }
  }

  function startEditing(testCase) {
    setEditingCase({
      ...testCase,
      testSteps: Array.isArray(testCase.testSteps)
        ? testCase.testSteps.join("\n")
        : testCase.testSteps || ""
    });
  }

  async function saveEditedCase() {
    if (!editingCase) return;

    try {
      const updatedCase = {
        ...editingCase,
        testSteps: String(editingCase.testSteps)
          .split("\n")
          .map((step) => step.trim())
          .filter(Boolean)
      };

      const response = await fetch(
        `${API_URL}/TestCase/${encodeURIComponent(editingCase.testCaseId)}`,
        {
          method: "PUT",
          headers: {
            "Content-Type": "application/json"
          },
          body: JSON.stringify(updatedCase)
        }
      );

      if (!response.ok) {
        throw new Error("Could not update test case.");
      }

      setEditingCase(null);
      setMessage("Test case updated successfully.");
      await loadTestCases();
    } catch (error) {
      setMessage(error.message);
    }
  }

  async function exportExcel() {
    try {
      const response = await fetch(`${API_URL}/ExcelExport/test-cases`);

      if (!response.ok) {
        throw new Error("Excel export failed.");
      }

      const blob = await response.blob();
      const downloadUrl = window.URL.createObjectURL(blob);
      const link = document.createElement("a");

      link.href = downloadUrl;
      link.download = "AI_Generated_TestCases.xlsx";
      document.body.appendChild(link);
      link.click();
      link.remove();

      window.URL.revokeObjectURL(downloadUrl);
      setMessage("Excel report downloaded successfully.");
    } catch (error) {
      setMessage(error.message);
    }
  }

  function renderDashboard() {
    return (
      <>
        <div className="page-heading">
          <div>
            <h1>Dashboard</h1>
            <p>Overview of your AI-powered QA testing workspace.</p>
          </div>
          <button className="secondary-button" onClick={loadTestCases}>
            Refresh
          </button>
        </div>

        <div className="dashboard-grid">
          <div className="dashboard-card">
            <span className="card-label">Total Test Cases</span>
            <strong>{loading ? "..." : testCases.length}</strong>
            <span className="card-description">Saved test cases</span>
          </div>

          <div className="dashboard-card">
            <span className="card-label">Backend Status</span>
            <strong className={apiStatus === "Connected" ? "success-text" : "error-text"}>
              {apiStatus}
            </strong>
            <span className="card-description">.NET 8 API</span>
          </div>

          <div className="dashboard-card">
            <span className="card-label">AI Model</span>
            <strong className="model-name">Gemini 2.5 Flash</strong>
            <span className="card-description">Google AI Studio Gemini API</span>
          </div>
        </div>

        <section className="content-panel">
          <h2>Quick Actions</h2>
          <div className="quick-actions">
            <button
              className="primary-button"
              onClick={() => {
                setMessage("");
                setActivePage("Generate Test Cases");
              }}
            >
              Generate Test Cases
            </button>

            <button
              className="secondary-button"
              onClick={() => setActivePage("Test Case Library")}
            >
              View Test Case Library
            </button>

            <button className="secondary-button" onClick={exportExcel}>
              Export Excel
            </button>
          </div>
        </section>
      </>
    );
  }

  function renderGeneratePage() {
    return (
      <>
        <div className="page-heading">
          <div>
            <h1>Generate Test Cases</h1>
            <p>Upload your requirement document and generate test cases using AI.</p>
          </div>
        </div>

        <section className="content-panel">
          <h2>Upload Requirements Document</h2>
          <p className="helper-text">
            Supported formats: PDF, DOCX and TXT. Maximum file size: 10 MB.
          </p>

          <div
            className="upload-area"
            onClick={() => fileInputRef.current?.click()}
          >
            <div className="upload-icon">â†‘</div>
            <strong>
              {selectedFile ? selectedFile.name : "Choose a requirements document"}
            </strong>
            <span>Click here to browse your files</span>

            <input
              ref={fileInputRef}
              type="file"
              accept=".pdf,.docx,.txt"
              onChange={handleFileChange}
              hidden
            />
          </div>

          {selectedFile && (
            <div className="selected-file">
              <span>{selectedFile.name}</span>
              <button
                className="text-button"
                onClick={() => {
                  setSelectedFile(null);
                  setUploadedFileName("");
                  if (fileInputRef.current) {
                    fileInputRef.current.value = "";
                  }
                }}
              >
                Remove
              </button>
            </div>
          )}

          <div className="generation-note">
            <strong>AI Model:</strong> Gemini 2.5 Flash
            <p>
              The current backend generates test cases based on the uploaded
              document requirements.
            </p>
          </div>

          <button
            className="primary-button generate-button"
            onClick={generateTestCases}
            disabled={!selectedFile || generating || uploading}
          >
            {uploading
              ? "Uploading..."
              : generating
                ? "Generating..."
                : "Generate Test Cases"}
          </button>

          {(generating || uploading) && (
            <div className="progress-track">
              <div className="progress-bar" />
            </div>
          )}

          {message && <p className="message-text">{message}</p>}
        </section>
      </>
    );
  }

  function renderLibraryPage() {
    return (
      <>
        <div className="page-heading">
          <div>
            <h1>Test Case Library</h1>
            <p>View, edit and manage your generated test cases.</p>
          </div>

          <button className="secondary-button" onClick={loadTestCases}>
            Refresh
          </button>
        </div>

        {editingCase && (
          <section className="content-panel edit-panel">
            <h2>Edit Test Case</h2>

            <label>Title</label>
            <input
              value={editingCase.title || ""}
              onChange={(e) =>
                setEditingCase({ ...editingCase, title: e.target.value })
              }
            />

            <label>Description</label>
            <textarea
              value={editingCase.description || ""}
              onChange={(e) =>
                setEditingCase({ ...editingCase, description: e.target.value })
              }
            />

            <label>Preconditions</label>
            <textarea
              value={editingCase.preconditions || ""}
              onChange={(e) =>
                setEditingCase({ ...editingCase, preconditions: e.target.value })
              }
            />

            <label>Test Steps â€” one step per line</label>
            <textarea
              rows="5"
              value={editingCase.testSteps}
              onChange={(e) =>
                setEditingCase({ ...editingCase, testSteps: e.target.value })
              }
            />

            <label>Expected Result</label>
            <textarea
              value={editingCase.expectedResult || ""}
              onChange={(e) =>
                setEditingCase({ ...editingCase, expectedResult: e.target.value })
              }
            />

            <div className="quick-actions">
              <button className="primary-button" onClick={saveEditedCase}>
                Save Changes
              </button>
              <button
                className="secondary-button"
                onClick={() => setEditingCase(null)}
              >
                Cancel
              </button>
            </div>
          </section>
        )}

        <section className="content-panel">
          <div className="table-heading">
            <h2>Generated Test Cases</h2>
            <span>{testCases.length} records</span>
          </div>

          {loading ? (
            <p className="helper-text">Loading test cases...</p>
          ) : testCases.length === 0 ? (
            <p className="empty-state">
              No test cases available. Generate test cases from a requirements document.
            </p>
          ) : (
            <div className="table-wrapper">
              <table>
                <thead>
                  <tr>
                    <th>Test Case ID</th>
                    <th>Title</th>
                    <th>Test Type</th>
                    <th>Priority</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {testCases.map((item, index) => (
                    <tr key={item.testCaseId || index}>
                      <td>{item.testCaseId || `TC-${index + 1}`}</td>
                      <td>{item.title || "Untitled test case"}</td>
                      <td>{item.testType || "â€”"}</td>
                      <td>{item.priority || "â€”"}</td>
                      <td>
                        <div className="table-actions">
                          <button
                            className="text-button"
                            onClick={() => startEditing(item)}
                          >
                            Edit
                          </button>
                          <button
                            className="text-button danger-text"
                            onClick={() => deleteTestCase(item.testCaseId)}
                          >
                            Delete
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      </>
    );
  }

  function renderReportsPage() {
    return (
      <>
        <div className="page-heading">
          <div>
            <h1>Reports & Export</h1>
            <p>Export your saved test cases into an Excel workbook.</p>
          </div>
        </div>

        <section className="content-panel">
          <h2>Excel Report</h2>
          <p className="helper-text">
            Download all saved test cases as an Excel file.
          </p>

          <div className="report-summary">
            <span>Total saved test cases</span>
            <strong>{testCases.length}</strong>
          </div>

          <button
            className="primary-button"
            onClick={exportExcel}
            disabled={testCases.length === 0}
          >
            Download Excel Report
          </button>

          {message && <p className="message-text">{message}</p>}
        </section>
      </>
    );
  }

  return (
    <div className="app-layout">
      <aside className="sidebar">
        <div className="brand">
          <div className="brand-icon">Q</div>
          <div>
            <strong>AI QA Agent</strong>
            <span>Testing Workspace</span>
          </div>
        </div>

        <div className="sidebar-label">WORKSPACE</div>

        <nav>
          {menu.map((item) => (
            <button
              key={item.name}
              className={`nav-item ${activePage === item.name ? "active" : ""}`}
              onClick={() => {
                setActivePage(item.name);
                setMessage("");
                if (item.name === "Test Case Library") loadTestCases();
              }}
            >
              <span className="nav-icon">{item.icon}</span>
              {item.name}
            </button>
          ))}
        </nav>

        <div className="sidebar-footer">
          <span className="status-dot" />
          Cloud AI Environment
        </div>
      </aside>

      <main className="main-area">
        <header className="topbar">
          <span>AI QA Testing Agent</span>
          <span className="topbar-status">
            <span className={`status-dot ${apiStatus === "Connected" ? "" : "offline"}`} />
            {apiStatus}
          </span>
        </header>

        <div className="page-content">
          {activePage === "Dashboard" && renderDashboard()}
          {activePage === "Generate Test Cases" && renderGeneratePage()}
          {activePage === "Test Case Library" && renderLibraryPage()}
          {activePage === "Reports & Export" && renderReportsPage()}

          {message && activePage !== "Generate Test Cases" &&
            activePage !== "Reports & Export" && (
              <p className="message-text">{message}</p>
            )}
        </div>
      </main>
    </div>
  );
}

export default App;
