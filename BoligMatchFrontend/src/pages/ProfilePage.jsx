import React from "react";
import axios from "axios";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { USERS_API_URL } from "../constants/api";
import { defaultAuthState } from "../utils/auth";
import { extractApiError } from "../utils/errors";
import { toInputValue, toNumberOrZero } from "../utils/format";
import { findUserByUsername } from "../utils/users";

export default function ProfilePage({
  auth = defaultAuthState,
  onAuthUpdate = () => {},
}) {
  const queryClient = useQueryClient();
  const [form, setForm] = React.useState(() => ({
    username: auth?.username || "",
    email: auth?.email || "",
    currentPassword: "",
    newPassword: "",
    confirmPassword: "",
    income1: "",
    income2: "",
    savings: "",
    debt1: "",
    debt2: "",
    maxDebtFactor: "",
    minPriceSetting: "",
    maxPriceSetting: "",
    minM2: "",
    preferredZipCodes: "",
    createdAt: auth?.createdAt || "",
  }));
  const [isSubmitting, setIsSubmitting] = React.useState(false);
  const [showPasswordChange, setShowPasswordChange] = React.useState(false);
  const [feedback, setFeedback] = React.useState({
    type: "",
    message: "",
  });

  // React Query for profile data
  const { data: user, isLoading, error } = useQuery({
    queryKey: ["user-profile", auth?.userId, auth?.username],
    queryFn: async () => {
      const config = auth?.token
        ? {
            headers: {
              Authorization: `Bearer ${auth.token}`,
            },
          }
        : undefined;

      // Håndter fallback logik hvis userId ikke findes
      if (auth?.userId) {
        const response = await axios.get(
          `${USERS_API_URL}/${auth.userId}`,
          config
        );
        return response.data;
      } else {
        // Fallback: hent alle brugere og find via username
        const response = await axios.get(USERS_API_URL, config);
        const users = Array.isArray(response.data) ? response.data : [];
        const foundUser = findUserByUsername(users, auth.username);
        if (!foundUser) {
          throw new Error(
            "Kunne ikke finde din brugerprofil. Log ud og ind igen."
          );
        }
        return foundUser;
      }
    },
    enabled: !!auth?.isLoggedIn && (!!auth?.userId || !!auth?.username),
    staleTime: 5 * 60 * 1000, // Cache i 5 min
  });

  // Opdater form state når auth props ændres
  React.useEffect(() => {
    setForm((prev) => ({
      ...prev,
      username: prev.username || auth?.username || "",
      email: prev.email || auth?.email || "",
      createdAt: prev.createdAt || auth?.createdAt || "",
    }));
  }, [auth?.username, auth?.email, auth?.createdAt]);

  // Opdater form state når user data kommer fra React Query
  React.useEffect(() => {
    if (!user) return;

    setForm((prev) => ({
      ...prev,
      username: user.username ? String(user.username) : prev.username,
      email: user.email ? String(user.email) : prev.email,
      income1: toInputValue(user.income1),
      income2: toInputValue(user.income2),
      savings: toInputValue(user.savings),
      debt1: toInputValue(user.debt1),
      debt2: toInputValue(user.debt2),
      maxDebtFactor: toInputValue(user.maxDebtFactor),
      minPriceSetting: toInputValue(user.minPriceSetting),
      maxPriceSetting: toInputValue(user.maxPriceSetting),
      minM2: toInputValue(user.minM2),
      preferredZipCodes: user.preferredZipCodes
        ? String(user.preferredZipCodes)
        : "",
      createdAt: user.createdAt ? String(user.createdAt) : prev.createdAt,
    }));

    // Opdater auth state hvis nødvendigt
    const nextAuthUpdate = {};
    if (user.id && user.id !== auth.userId) {
      nextAuthUpdate.userId = user.id;
    }
    if (user.email && user.email !== auth.email) {
      nextAuthUpdate.email = user.email;
    }
    if (user.createdAt && user.createdAt !== auth.createdAt) {
      nextAuthUpdate.createdAt = user.createdAt;
    }
    if (Object.keys(nextAuthUpdate).length > 0) {
      onAuthUpdate(nextAuthUpdate);
    }
  }, [user, auth.userId, auth.email, auth.createdAt, onAuthUpdate]);

  const handleSubmit = async (event) => {
    event.preventDefault();
    if (isSubmitting) return;

    const userId = auth?.userId;
    const username = form.username.trim();
    const email = form.email.trim();
    const currentPassword = form.currentPassword;

    if (!userId) {
      setFeedback({
        type: "error",
        message: "Vi kunne ikke finde dit bruger-id. Log ud og ind igen.",
      });
      return;
    }

    if (!username || !email) {
      setFeedback({
        type: "error",
        message: "Udfyld brugernavn og email.",
      });
      return;
    }

    if (!currentPassword) {
      setFeedback({
        type: "error",
        message: "Indtast din nuværende adgangskode for at gemme.",
      });
      return;
    }

    let passwordToSend = currentPassword;

    if (showPasswordChange) {
      const newPassword = form.newPassword;
      const confirmPassword = form.confirmPassword;

      if (!newPassword || !confirmPassword) {
        setFeedback({
          type: "error",
          message: "Udfyld ny adgangskode to gange.",
        });
        return;
      }

      if (newPassword !== confirmPassword) {
        setFeedback({
          type: "error",
          message: "De nye adgangskoder matcher ikke.",
        });
        return;
      }

      passwordToSend = newPassword;
    }

    setIsSubmitting(true);
    setFeedback({ type: "", message: "" });

    try {
      const createdAt =
        form.createdAt.trim() || auth?.createdAt || new Date().toISOString();
      const payload = {
        id: userId,
        username,
        email,
        passwordHash: passwordToSend,
        income1: toNumberOrZero(form.income1),
        income2: toNumberOrZero(form.income2),
        savings: toNumberOrZero(form.savings),
        debt1: toNumberOrZero(form.debt1),
        debt2: toNumberOrZero(form.debt2),
        maxDebtFactor: toNumberOrZero(form.maxDebtFactor),
        minPriceSetting: toNumberOrZero(form.minPriceSetting),
        maxPriceSetting: toNumberOrZero(form.maxPriceSetting),
        minM2: toNumberOrZero(form.minM2),
        preferredZipCodes: form.preferredZipCodes.trim(),
        createdAt,
      };

      const config = auth?.token
        ? {
            headers: {
              Authorization: `Bearer ${auth.token}`,
            },
          }
        : undefined;

      await axios.put(`${USERS_API_URL}/${userId}`, payload, config);

      // Invalidate cache så data refetches
      queryClient.invalidateQueries({
        queryKey: ["user-profile", userId, username],
      });

      setFeedback({
        type: "success",
        message: "Profil gemt.",
      });
      onAuthUpdate({
        username,
        userId,
        email,
        createdAt,
      });
      setForm((prev) => ({
        ...prev,
        createdAt,
        currentPassword: "",
        newPassword: "",
        confirmPassword: "",
      }));
      setShowPasswordChange(false);
    } catch (error) {
      setFeedback({ type: "error", message: extractApiError(error) });
    } finally {
      setIsSubmitting(false);
    }
  };

  const profileError = error ? extractApiError(error) : "";
  const isSaveDisabled = isSubmitting || isLoading || !auth?.userId;

  return (
    <section className="static-page form-card profile-card">
      <h2>Profil</h2>
      <p>Opdater dine indstillinger og finansielle rammer.</p>
      {isLoading && (
        <div className="status-chip loading">Henter profil...</div>
      )}
      {profileError && <div className="status-chip error">{profileError}</div>}
      {!profileError && !isLoading && !auth?.userId && (
        <div className="status-chip error">
          Vi kunne ikke finde dit bruger-id. Log ud og ind igen.
        </div>
      )}
      <form className="auth-form profile-form" onSubmit={handleSubmit}>
        <div className="profile-section">
          <div className="profile-section-header">
            <h3>Profiloplysninger</h3>
            <p className="profile-hint">
              Tomme talfelter gemmes som 0. Oprettet vises som ISO dato.
            </p>
          </div>
          <div className="profile-meta">
            <div className="profile-readonly">
              <span>Bruger ID</span>
              <output>{auth?.userId ?? "Ikke fundet"}</output>
            </div>
            <div className="profile-readonly">
              <span>Oprettet (ISO)</span>
              <output>{form.createdAt || "Ikke angivet"}</output>
            </div>
          </div>
          <div className="profile-grid">
            <label>
              Brugernavn
              <input
                type="text"
                placeholder="Dit brugernavn"
                value={form.username}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    username: event.target.value,
                  }))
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
                  setForm((prev) => ({
                    ...prev,
                    email: event.target.value,
                  }))
                }
                required
              />
            </label>
          </div>
        </div>

        <div className="profile-section">
          <div className="profile-section-header">
            <h3>Sikkerhed</h3>
            <p className="profile-section-text">
              Bekræft ændringer med din nuværende adgangskode.
            </p>
          </div>
          <div className="profile-grid">
            <label>
              Nuværende adgangskode
              <input
                type="password"
                placeholder="********"
                value={form.currentPassword}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    currentPassword: event.target.value,
                  }))
                }
                autoComplete="current-password"
                required
              />
            </label>
          </div>
          <button
            type="button"
            className="secondary-link profile-toggle"
            onClick={() => {
              setShowPasswordChange((prev) => !prev);
              setForm((prev) => ({
                ...prev,
                newPassword: "",
                confirmPassword: "",
              }));
            }}
          >
            {showPasswordChange ? "Annuller" : "Skift adgangskode"}
          </button>
          {showPasswordChange && (
            <div className="profile-grid">
              <label>
                Ny adgangskode
                <input
                  type="password"
                  placeholder="Mindst 8 tegn"
                  minLength={8}
                  value={form.newPassword}
                  onChange={(event) =>
                    setForm((prev) => ({
                      ...prev,
                      newPassword: event.target.value,
                    }))
                  }
                  autoComplete="new-password"
                />
              </label>
              <label>
                Bekræft ny adgangskode
                <input
                  type="password"
                  placeholder="Gentag adgangskode"
                  minLength={8}
                  value={form.confirmPassword}
                  onChange={(event) =>
                    setForm((prev) => ({
                      ...prev,
                      confirmPassword: event.target.value,
                    }))
                  }
                  autoComplete="new-password"
                />
              </label>
            </div>
          )}
        </div>

        <div className="profile-section">
          <div className="profile-section-header">
            <h3>Indkomst og gæld</h3>
          </div>
          <div className="profile-grid">
            <label>
              Indkomst 1
              <input
                type="number"
                placeholder="Fx 350000"
                value={form.income1}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    income1: event.target.value,
                  }))
                }
              />
            </label>
            <label>
              Indkomst 2
              <input
                type="number"
                placeholder="Fx 320000"
                value={form.income2}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    income2: event.target.value,
                  }))
                }
              />
            </label>
            <label>
              Opsparing
              <input
                type="number"
                placeholder="Fx 200000"
                value={form.savings}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    savings: event.target.value,
                  }))
                }
              />
            </label>
            <label>
              Gæld 1
              <input
                type="number"
                placeholder="Fx 150000"
                value={form.debt1}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    debt1: event.target.value,
                  }))
                }
              />
            </label>
            <label>
              Gæld 2
              <input
                type="number"
                placeholder="Fx 50000"
                value={form.debt2}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    debt2: event.target.value,
                  }))
                }
              />
            </label>
            <label>
              Maks gældsfaktor
              <input
                type="number"
                placeholder="Fx 4"
                value={form.maxDebtFactor}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    maxDebtFactor: event.target.value,
                  }))
                }
              />
            </label>
          </div>
        </div>

        <div className="profile-section">
          <div className="profile-section-header">
            <h3>Boligindstillinger</h3>
          </div>
          <div className="profile-grid">
            <label>
              Min pris
              <input
                type="number"
                placeholder="Fx 1500000"
                value={form.minPriceSetting}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    minPriceSetting: event.target.value,
                  }))
                }
              />
            </label>
            <label>
              Max pris
              <input
                type="number"
                placeholder="Fx 4500000"
                value={form.maxPriceSetting}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    maxPriceSetting: event.target.value,
                  }))
                }
              />
            </label>
            <label>
              Min m2
              <input
                type="number"
                placeholder="Fx 85"
                value={form.minM2}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    minM2: event.target.value,
                  }))
                }
              />
            </label>
            <label>
              Foretrukne postnumre
              <input
                type="text"
                placeholder="9000, 9220"
                value={form.preferredZipCodes}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    preferredZipCodes: event.target.value,
                  }))
                }
              />
            </label>
          </div>
        </div>
        <div className="profile-actions">
          <button
            type="submit"
            className="primary-link"
            disabled={isSaveDisabled}
          >
            {isSubmitting ? "Gemmer..." : "Gem indstillinger"}
          </button>
          {feedback.message && (
            <span
              className={`chat-hint${
                feedback.type === "error" ? " error" : ""
              }`}
              role={feedback.type === "error" ? "alert" : "status"}
            >
              {feedback.message}
            </span>
          )}
        </div>
      </form>
    </section>
  );
}
