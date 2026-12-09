import React from "react";
import axios from "axios";
import { LOGIN_API_URL } from "../constants/api";
import { buildAuthStateFromLogin } from "../utils/auth";
import { extractApiError } from "../utils/errors";

export default function LoginPage({ onLogin = () => {} }) {
  const [form, setForm] = React.useState({
    username: "",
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
    const password = form.password;

    if (!username || !password) {
      setFeedback({
        type: "error",
        message: "Udfyld brugernavn og adgangskode.",
      });
      return;
    }

    setIsSubmitting(true);
    setFeedback({ type: "", message: "" });

    try {
      const payload = {
        username,
        password,
      };

      const response = await axios.post(LOGIN_API_URL, payload);
      const nextAuth = buildAuthStateFromLogin(response.data, username);
      onLogin(nextAuth);

      setFeedback({
        type: "success",
        message: "Logget ind!",
      });
      setForm({ username: "", password: "" });
    } catch (error) {
      setFeedback({ type: "error", message: extractApiError(error) });
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <section className="static-page form-card">
      <h2>Login</h2>
      <p>Log ind for at fortsætte dine gemte matches og chatforløb.</p>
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
          Adgangskode
          <input
            type="password"
            placeholder="********"
            value={form.password}
            onChange={(event) =>
              setForm((prev) => ({ ...prev, password: event.target.value }))
            }
            required
          />
        </label>
        <button type="submit" className="primary-link" disabled={isSubmitting}>
          {isSubmitting ? "Logger ind..." : "Log ind"}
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
