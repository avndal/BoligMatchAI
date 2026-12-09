import React from "react";
import axios from "axios";
import { USERS_API_URL } from "../constants/api";
import { extractApiError } from "../utils/errors";

export default function SignupPage() {
  const [form, setForm] = React.useState({
    username: "",
    email: "",
    password: "",
  });
  const [isSubmitting, setIsSubmitting] = React.useState(false);
  const [feedback, setFeedback] = React.useState({
    type: "",
    message: "",
  });

  const handleSubmit = async (event) => {
    event.preventDefault();
    if (isSubmitting) return;

    const username = form.username.trim();
    const email = form.email.trim();
    const password = form.password;

    if (!username || !email || !password) {
      setFeedback({
        type: "error",
        message: "Udfyld brugernavn, email og adgangskode.",
      });
      return;
    }

    setIsSubmitting(true);
    setFeedback({ type: "", message: "" });

    try {
      const payload = {
        id: 0,
        username,
        email,
        passwordHash: password,
        income1: 0,
        income2: 0,
        savings: 0,
        debt1: 0,
        debt2: 0,
        maxDebtFactor: 0,
        minPriceSetting: 0,
        maxPriceSetting: 0,
        minM2: 0,
        preferredZipCodes: "",
        createdAt: new Date().toISOString(),
      };

      await axios.post(USERS_API_URL, payload);

      setFeedback({
        type: "success",
        message: "Bruger oprettet! Du kan nu logge ind.",
      });
      setForm({ username: "", email: "", password: "" });
    } catch (error) {
      setFeedback({ type: "error", message: extractApiError(error) });
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <section className="static-page form-card">
      <h2>Opret bruger</h2>
      <p>Opret en profil for at gemme boliger og aktivere AI chatten.</p>
      <form className="auth-form" onSubmit={handleSubmit}>
        <label>
          Brugernavn
          <input
            type="text"
            placeholder="Dit brugernavn"
            value={form.username}
            onChange={(event) =>
              setForm((prev) => ({ ...prev, username: event.target.value }))
            }
            required
          />
        </label>
        <label>
          Email adresse
          <input
            type="email"
            placeholder="dig@eksempel.dk"
            value={form.email}
            onChange={(event) =>
              setForm((prev) => ({ ...prev, email: event.target.value }))
            }
            required
          />
        </label>
        <label>
          Vælg adgangskode
          <input
            type="password"
            placeholder="Mindst 8 tegn"
            minLength={8}
            value={form.password}
            onChange={(event) =>
              setForm((prev) => ({ ...prev, password: event.target.value }))
            }
            required
          />
        </label>
        <button type="submit" className="primary-link" disabled={isSubmitting}>
          {isSubmitting ? "Opretter..." : "Opret profil"}
        </button>
        {feedback.message && (
          <span
            className={`chat-hint${feedback.type === "error" ? " error" : ""}`}
            role={feedback.type === "error" ? "alert" : "status"}
          >
            {feedback.message}
          </span>
        )}
      </form>
    </section>
  );
}
