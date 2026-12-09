import React from "react";
import axios from "axios";
import {
  BOLIGSIDEN_OPTIONS_API_URL,
  BOLIGSIDEN_OPTIONS_RESET_API_URL,
} from "../constants/api";
import { defaultAuthState } from "../utils/auth";
import { extractApiError } from "../utils/errors";
import {
  BOLIGTYPE_OPTIONS,
  BOLIGSIDEN_SELECTOR_FIELDS,
  buildBoligsidenOptionsPayload,
  createBoligsidenOptionsForm,
} from "../utils/boligsidenOptions";

export default function BoligsidenScraperOptionsPage({
  auth = defaultAuthState,
}) {
  const [form, setForm] = React.useState(() => createBoligsidenOptionsForm());
  const [baselineForm, setBaselineForm] = React.useState(() =>
    createBoligsidenOptionsForm()
  );
  const [baselineJson, setBaselineJson] = React.useState(() =>
    JSON.stringify(createBoligsidenOptionsForm())
  );
  const [isLoading, setIsLoading] = React.useState(false);
  const [isSaving, setIsSaving] = React.useState(false);
  const [isResetting, setIsResetting] = React.useState(false);
  const [loadError, setLoadError] = React.useState("");
  const [feedback, setFeedback] = React.useState({ type: "", message: "" });
  const [showSelectors, setShowSelectors] = React.useState(false);
  const [showJsonPreview, setShowJsonPreview] = React.useState(false);

  const commitBaseline = React.useCallback((nextForm) => {
    setBaselineForm(nextForm);
    setBaselineJson(JSON.stringify(nextForm));
  }, []);

  const buildConfig = React.useCallback(() => {
    return auth?.token
      ? {
          headers: {
            Authorization: `Bearer ${auth.token}`,
          },
        }
      : undefined;
  }, [auth?.token]);

  const loadOptions = React.useCallback(async () => {
    setIsLoading(true);
    setLoadError("");

    try {
      const response = await axios.get(
        BOLIGSIDEN_OPTIONS_API_URL,
        buildConfig()
      );
      const nextForm = createBoligsidenOptionsForm(response.data);
      setForm(nextForm);
      commitBaseline(nextForm);
    } catch (error) {
      setLoadError(extractApiError(error));
    } finally {
      setIsLoading(false);
    }
  }, [buildConfig, commitBaseline]);

  React.useEffect(() => {
    void loadOptions();
  }, [loadOptions]);

  const formJson = React.useMemo(() => JSON.stringify(form), [form]);
  const isDirty = formJson !== baselineJson;

  const payloadPreview = React.useMemo(
    () => buildBoligsidenOptionsPayload(form),
    [form]
  );

  const handleReload = () => {
    setFeedback({ type: "", message: "" });
    void loadOptions();
  };

  const handleUndo = () => {
    setForm(baselineForm);
    setFeedback({ type: "", message: "" });
  };

  const handleSave = async (event) => {
    event.preventDefault();
    if (isSaving) return;

    setIsSaving(true);
    setFeedback({ type: "", message: "" });

    try {
      const payload = buildBoligsidenOptionsPayload(form);
      const response = await axios.put(
        BOLIGSIDEN_OPTIONS_API_URL,
        payload,
        buildConfig()
      );

      const nextForm = response.data
        ? createBoligsidenOptionsForm(response.data)
        : form;

      setForm(nextForm);
      commitBaseline(nextForm);
      setFeedback({ type: "success", message: "Indstillinger gemt." });
    } catch (error) {
      setFeedback({ type: "error", message: extractApiError(error) });
    } finally {
      setIsSaving(false);
    }
  };

  const handleReset = async () => {
    if (isResetting) return;

    const confirmed = window.confirm(
      "Nulstil Boligsiden-scraper indstillinger til default?"
    );
    if (!confirmed) return;

    setIsResetting(true);
    setFeedback({ type: "", message: "" });

    try {
      const response = await axios.post(
        BOLIGSIDEN_OPTIONS_RESET_API_URL,
        {},
        buildConfig()
      );

      if (response.data) {
        const nextForm = createBoligsidenOptionsForm(response.data);
        setForm(nextForm);
        commitBaseline(nextForm);
      } else {
        await loadOptions();
      }

      setFeedback({
        type: "success",
        message: "Indstillinger nulstillet.",
      });
    } catch (error) {
      setFeedback({ type: "error", message: extractApiError(error) });
    } finally {
      setIsResetting(false);
    }
  };

  const copyToClipboard = async (text) => {
    if (navigator.clipboard?.writeText) {
      await navigator.clipboard.writeText(text);
      return;
    }

    const textarea = document.createElement("textarea");
    textarea.value = text;
    textarea.setAttribute("readonly", "true");
    textarea.style.position = "fixed";
    textarea.style.left = "-9999px";
    document.body.appendChild(textarea);
    textarea.select();
    const succeeded = document.execCommand("copy");
    document.body.removeChild(textarea);

    if (!succeeded) {
      throw new Error("Kunne ikke kopiere til udklipsholder.");
    }
  };

  const handleCopyJson = async () => {
    try {
      await copyToClipboard(JSON.stringify(payloadPreview, null, 2));
      setFeedback({ type: "success", message: "JSON kopieret." });
    } catch (error) {
      setFeedback({ type: "error", message: extractApiError(error) });
    }
  };

  const isBusy = isLoading || isSaving || isResetting;
  const isSaveDisabled = isBusy || !isDirty;

  return (
    <section className="static-page form-card scraper-options-card">
      <div className="scraper-options-header">
        <div>
          <h2>Boligsiden Scraper Options</h2>
          <p>
            Rediger backend indstillinger via{" "}
            <code>/api/scraping/boligsiden/options</code>. Tomme talfelter gemmes
            som 0.
          </p>
          <div className="status-chip warning">
            Advarsel: Ændringer i disse indstillinger kan ødelægge scraperen.
            Foretag ændringer med forsigtighed.
          </div>
        </div>
        <div className="scraper-options-header-actions">
          <button
            type="button"
            className="secondary-link"
            onClick={handleReload}
            disabled={isBusy}
          >
            Genindlæs
          </button>
          <button
            type="button"
            className="secondary-link"
            onClick={() => setShowJsonPreview((prev) => !prev)}
            disabled={isBusy}
          >
            {showJsonPreview ? "Skjul JSON" : "Vis JSON"}
          </button>
        </div>
      </div>

      {isLoading && (
        <div className="status-chip loading">Henter indstillinger...</div>
      )}
      {loadError && <div className="status-chip error">{loadError}</div>}

      <form className="auth-form options-form" onSubmit={handleSave}>
        <div className="profile-section">
          <div className="profile-section-header">
            <h3>Grundlæggende</h3>
          </div>
          <div className="profile-grid options-grid">
            <label>
              baseUrl
              <input
                type="text"
                placeholder="https://www.boligsiden.dk"
                value={form.baseUrl}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    baseUrl: event.target.value,
                  }))
                }
              />
            </label>
            <label>
              Boligtype
              <select
                value={form.searchPath}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    searchPath: event.target.value,
                  }))
                }
              >
                {BOLIGTYPE_OPTIONS.map((opt) => (
                  <option key={opt.value} value={opt.value}>
                    {opt.label}
                  </option>
                ))}
              </select>
            </label>
            <label>
              searchPath
              <input
                type="text"
                placeholder="/til-salg"
                value={form.searchPath}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    searchPath: event.target.value,
                  }))
                }
              />
            </label>
            <label className="checkbox-label">
              <input
                type="checkbox"
                checked={form.headless}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    headless: event.target.checked,
                  }))
                }
              />
              headless
            </label>
          </div>
        </div>

        <div className="profile-section">
          <div className="profile-section-header">
            <h3>Timeouts & navigation</h3>
          </div>
          <div className="profile-grid options-grid">
            <label>
              defaultTimeoutSeconds
              <input
                type="number"
                placeholder="0"
                value={form.defaultTimeoutSeconds}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    defaultTimeoutSeconds: event.target.value,
                  }))
                }
              />
            </label>
            <label>
              postNavigationDelayMs
              <input
                type="number"
                placeholder="0"
                value={form.postNavigationDelayMs}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    postNavigationDelayMs: event.target.value,
                  }))
                }
              />
            </label>
            <label>
              searchResultsReadyTimeoutSeconds
              <input
                type="number"
                placeholder="0"
                value={form.searchResultsReadyTimeoutSeconds}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    searchResultsReadyTimeoutSeconds: event.target.value,
                  }))
                }
              />
            </label>
            <label>
              interactiveChallengeSolveTimeoutSeconds
              <input
                type="number"
                placeholder="0"
                value={form.interactiveChallengeSolveTimeoutSeconds}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    interactiveChallengeSolveTimeoutSeconds: event.target.value,
                  }))
                }
              />
            </label>
          </div>
          <div className="options-checkbox-row">
            <label className="checkbox-label">
              <input
                type="checkbox"
                checked={form.allowUiFilterFallback}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    allowUiFilterFallback: event.target.checked,
                  }))
                }
              />
              allowUiFilterFallback
            </label>
            <label className="checkbox-label">
              <input
                type="checkbox"
                checked={form.allowInteractiveChallengeSolve}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    allowInteractiveChallengeSolve: event.target.checked,
                  }))
                }
              />
              allowInteractiveChallengeSolve
            </label>
          </div>
        </div>

        <div className="profile-section">
          <div className="profile-section-header">
            <h3>Caching</h3>
          </div>
          <div className="options-checkbox-row">
            <label className="checkbox-label">
              <input
                type="checkbox"
                checked={form.enableCaching}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    enableCaching: event.target.checked,
                  }))
                }
              />
              enableCaching
            </label>
            <label className="checkbox-label">
              <input
                type="checkbox"
                checked={form.cacheSearchResults}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    cacheSearchResults: event.target.checked,
                  }))
                }
              />
              cacheSearchResults
            </label>
            <label className="checkbox-label">
              <input
                type="checkbox"
                checked={form.cachePropertyDetails}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    cachePropertyDetails: event.target.checked,
                  }))
                }
              />
              cachePropertyDetails
            </label>
          </div>
          <div className="profile-grid options-grid">
            <label>
              cacheDurationMinutes
              <input
                type="number"
                placeholder="0"
                value={form.cacheDurationMinutes}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    cacheDurationMinutes: event.target.value,
                  }))
                }
              />
            </label>
            <label>
              cacheMaxEntries
              <input
                type="number"
                placeholder="0"
                value={form.cacheMaxEntries}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    cacheMaxEntries: event.target.value,
                  }))
                }
              />
            </label>
            <label>
              cacheDirectory
              <input
                type="text"
                placeholder="C:\\\\cache\\\\boligsiden"
                value={form.cacheDirectory}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    cacheDirectory: event.target.value,
                  }))
                }
              />
            </label>
          </div>
        </div>

        <div className="profile-section">
          <div className="profile-section-header options-section-header">
            <h3>Selectors</h3>
            <button
              type="button"
              className="secondary-link"
              onClick={() => setShowSelectors((prev) => !prev)}
              disabled={isBusy}
            >
              {showSelectors ? "Skjul" : "Vis"}
            </button>
          </div>
          {showSelectors && (
            <div className="selectors-grid">
              {BOLIGSIDEN_SELECTOR_FIELDS.map(({ key, label }) => (
                <label key={key}>
                  {label}
                  <input
                    type="text"
                    placeholder="CSS selector"
                    value={form.selectors[key]}
                    onChange={(event) =>
                      setForm((prev) => ({
                        ...prev,
                        selectors: {
                          ...prev.selectors,
                          [key]: event.target.value,
                        },
                      }))
                    }
                  />
                </label>
              ))}
            </div>
          )}
        </div>

        <div className="profile-actions scraper-options-actions">
          <button
            type="submit"
            className="primary-link"
            disabled={isSaveDisabled}
          >
            {isSaving
              ? "Gemmer..."
              : isDirty
                ? "Gem ændringer"
                : "Ingen ændringer"}
          </button>
          <button
            type="button"
            className="secondary-link"
            onClick={handleUndo}
            disabled={isBusy || !isDirty}
          >
            Fortryd
          </button>
          <button
            type="button"
            className="secondary-link"
            onClick={handleReset}
            disabled={isBusy}
          >
            {isResetting ? "Nulstiller..." : "Nulstil til default"}
          </button>
          {feedback.message && (
            <span
              className={`chat-hint${feedback.type === "error" ? " error" : ""}`}
              role={feedback.type === "error" ? "alert" : "status"}
            >
              {feedback.message}
            </span>
          )}
        </div>
      </form>

      {showJsonPreview && (
        <div className="profile-section">
          <div className="profile-section-header options-section-header">
            <h3>PUT payload preview</h3>
            <button
              type="button"
              className="secondary-link"
              onClick={handleCopyJson}
              disabled={isBusy}
            >
              Kopiér JSON
            </button>
          </div>
          <pre className="scraper-options-json">
            {JSON.stringify(payloadPreview, null, 2)}
          </pre>
        </div>
      )}
    </section>
  );
}
