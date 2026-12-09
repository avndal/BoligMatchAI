const AUTH_STORAGE_KEY = "boligmatchAuth";

export const defaultAuthState = {
  isLoggedIn: false,
  username: "",
  userId: null,
  email: "",
  token: "",
  createdAt: "",
};

export const readAuthFromStorage = () => {
  if (typeof window === "undefined") {
    return { ...defaultAuthState };
  }

  const legacyToken = localStorage.getItem("authToken") || "";

  try {
    const raw = localStorage.getItem(AUTH_STORAGE_KEY);
    if (raw) {
      const stored = JSON.parse(raw);
      if (stored && typeof stored === "object") {
        const token = stored.token || legacyToken || "";
        const username = stored.username || "";
        const userId =
          stored.userId !== undefined && stored.userId !== null
            ? stored.userId
            : null;
        const email = stored.email || "";
        const createdAt = stored.createdAt || "";

        return {
          ...defaultAuthState,
          ...stored,
          token,
          username,
          userId,
          email,
          createdAt,
          isLoggedIn: Boolean(username || token),
        };
      }
    }
  } catch {
    // Ignore invalid local storage.
  }

  if (legacyToken) {
    return {
      ...defaultAuthState,
      token: legacyToken,
      isLoggedIn: true,
    };
  }

  return { ...defaultAuthState };
};

export const persistAuthToStorage = (auth) => {
  if (typeof window === "undefined") {
    return;
  }

  localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(auth));

  if (auth.token) {
    localStorage.setItem("authToken", auth.token);
  } else {
    localStorage.removeItem("authToken");
  }
};

export const clearAuthStorage = () => {
  if (typeof window === "undefined") {
    return;
  }

  localStorage.removeItem(AUTH_STORAGE_KEY);
  localStorage.removeItem("authToken");
};

export const buildAuthStateFromLogin = (data, fallbackUsername) => {
  if (!data || typeof data !== "object") {
    const username = fallbackUsername || "";

    return {
      ...defaultAuthState,
      isLoggedIn: Boolean(username),
      username,
    };
  }

  const token =
    data.token || data.accessToken || data.jwt || data.bearerToken || "";

  const user = data.user && typeof data.user === "object" ? data.user : null;

  const username =
    data.username ||
    data.userName ||
    user?.username ||
    user?.userName ||
    fallbackUsername ||
    "";

  const userId = data.id ?? data.userId ?? user?.id ?? user?.userId ?? null;

  const email = data.email || user?.email || "";
  const createdAt = data.createdAt || user?.createdAt || "";

  return {
    isLoggedIn: Boolean(username || token),
    username,
    userId,
    email,
    token,
    createdAt,
  };
};
