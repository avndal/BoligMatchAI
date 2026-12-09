import React from "react";
import "./App.css";
import {
  BrowserRouter as Router,
  Routes,
  Route,
  NavLink,
  Link,
  Navigate,
} from "react-router-dom";
import PropertyBrowser from "./pages/PropertyBrowser";
import AboutPage from "./pages/AboutPage";
import AiChatPage from "./pages/AiChatPage";
import LoginPage from "./pages/LoginPage";
import SignupPage from "./pages/SignupPage";
import ProfilePage from "./pages/ProfilePage";
import BoligsidenScraperOptionsPage from "./pages/BoligsidenScraperOptionsPage";
import NotFoundPage from "./pages/NotFoundPage";
import AiChatWidget from "./components/AiChatWidget";
import {
  clearAuthStorage,
  defaultAuthState,
  persistAuthToStorage,
  readAuthFromStorage,
} from "./utils/auth";

const navLinkClassName = ({ isActive }) => (isActive ? "active" : undefined);

export default function App() {
  const [auth, setAuth] = React.useState(() => readAuthFromStorage());

  const handleLogin = (nextAuth) => {
    const normalized = {
      ...defaultAuthState,
      ...nextAuth,
    };
    normalized.isLoggedIn = Boolean(normalized.username || normalized.token);
    setAuth(normalized);
    persistAuthToStorage(normalized);
  };

  const handleAuthUpdate = (updates) => {
    setAuth((prev) => {
      const nextAuth = {
        ...prev,
        ...updates,
      };
      nextAuth.isLoggedIn = Boolean(nextAuth.username || nextAuth.token);
      persistAuthToStorage(nextAuth);
      return nextAuth;
    });
  };

  const handleLogout = () => {
    setAuth({ ...defaultAuthState });
    clearAuthStorage();
  };

  return (
    <Router>
      <div className="app-shell">
        <header className="hero-header">
          <div className="brand-side">
            <Link className="logo-link" to="/">
              <img className="logo" src="/vite.png" alt="BoligMatch AI logo" />
            </Link>
            <div className="hero-copy">
              <p className="eyebrow-text">BoligMatch AI</p>
              <h1>Vi finder boligen, der matcher dine drømme</h1>
              <p className="sub-text">
                Sæt filtre, gem dine favoritter og lad AI'en arbejde for dig.
              </p>
            </div>
          </div>

          <div className="nav-side">
            <nav className="main-nav">
              <NavLink to="/about" className={navLinkClassName}>
                About
              </NavLink>
              <NavLink to="/ai-chat" className={navLinkClassName}>
                AI Chat
              </NavLink>
              <NavLink
                to="/sign-up"
                className={({ isActive }) =>
                  `primary-link${isActive ? " active" : ""}`
                }
              >
                Opret Bruger
              </NavLink>
            </nav>
            <div className="auth-status">
              <span
                className={`auth-badge${
                  auth.isLoggedIn ? " logged-in" : " logged-out"
                }`}
              >
                {auth.isLoggedIn
                  ? `Logget ind som ${auth.username || "ukendt"}`
                  : "Ikke logget ind"}
              </span>
              <div className="auth-actions">
                {auth.isLoggedIn ? (
                  <>
                    <NavLink to="/profile" className="secondary-link">
                      Profil
                    </NavLink>
                    <NavLink
                      to="/scraping/boligsiden/options"
                      className="secondary-link"
                    >
                      Scraper
                    </NavLink>
                    <button
                      type="button"
                      className="text-button"
                      onClick={handleLogout}
                    >
                      Log ud
                    </button>
                  </>
                ) : (
                  <NavLink to="/login" className="secondary-link">
                    Log ind
                  </NavLink>
                )}
              </div>
            </div>
          </div>
        </header>

        <main className="main-content">
          <Routes>
            <Route path="/" element={<PropertyBrowser />} />
            <Route path="/about" element={<AboutPage />} />
            <Route path="/ai-chat" element={<AiChatPage />} />
            <Route path="/login" element={<LoginPage onLogin={handleLogin} />} />
            <Route
              path="/profile"
              element={
                auth.isLoggedIn ? (
                  <ProfilePage auth={auth} onAuthUpdate={handleAuthUpdate} />
                ) : (
                  <Navigate to="/login" replace />
                )
              }
            />
            <Route
              path="/scraping/boligsiden/options"
              element={
                auth.isLoggedIn ? (
                  <BoligsidenScraperOptionsPage auth={auth} />
                ) : (
                  <Navigate to="/login" replace />
                )
              }
            />
            <Route path="/sign-up" element={<SignupPage />} />
            <Route path="*" element={<NotFoundPage />} />
          </Routes>
        </main>
        <AiChatWidget />
      </div>
    </Router>
  );
}
