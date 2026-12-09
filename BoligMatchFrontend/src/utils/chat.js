import axios from "axios";
import { USERS_API_URL } from "../constants/api";
import { readAuthFromStorage } from "./auth";
import { selectCurrentUserForContext, toSafeUserForContext } from "./users";

const parseCachedValue = (value) => {
  if (typeof value !== "string") {
    return value;
  }

  try {
    return JSON.parse(value);
  } catch {
    return value;
  }
};

const readStorageSnapshot = (storage) => {
  if (!storage) {
    return {};
  }

  const snapshot = {};

  for (let index = 0; index < storage.length; index += 1) {
    const key = storage.key(index);
    if (!key) continue;

    const raw = storage.getItem(key);
    if (raw === null) continue;

    snapshot[key] = parseCachedValue(raw);
  }

  return snapshot;
};

const formatContextValue = (value) => {
  if (value === null || value === undefined) {
    return "";
  }

  return String(value);
};

const buildContextSummaryLines = (currentUser) => {
  if (!currentUser) {
    return ["currentUser: none"];
  }

  return [
    "currentUser:",
    `id=${formatContextValue(currentUser.id)}`,
    `username=${formatContextValue(currentUser.username)}`,
    `email=${formatContextValue(currentUser.email)}`,
    `income1=${formatContextValue(currentUser.income1)}`,
    `income2=${formatContextValue(currentUser.income2)}`,
    `savings=${formatContextValue(currentUser.savings)}`,
    `debt1=${formatContextValue(currentUser.debt1)}`,
    `debt2=${formatContextValue(currentUser.debt2)}`,
    `maxDebtFactor=${formatContextValue(currentUser.maxDebtFactor)}`,
    `minPriceSetting=${formatContextValue(currentUser.minPriceSetting)}`,
    `maxPriceSetting=${formatContextValue(currentUser.maxPriceSetting)}`,
    `minM2=${formatContextValue(currentUser.minM2)}`,
    `preferredZipCodes=${formatContextValue(currentUser.preferredZipCodes)}`,
    `createdAt=${formatContextValue(currentUser.createdAt)}`,
  ];
};

const safeStringify = (value) => {
  const seen = new WeakSet();

  try {
    return JSON.stringify(value, (key, nextValue) => {
      void key;

      if (typeof nextValue === "bigint") {
        return nextValue.toString();
      }

      if (typeof nextValue === "function") {
        return "[function]";
      }

      if (typeof nextValue === "symbol") {
        return String(nextValue);
      }

      if (nextValue instanceof Error) {
        return {
          message: nextValue.message,
          stack: nextValue.stack,
        };
      }

      if (nextValue && typeof nextValue === "object") {
        if (seen.has(nextValue)) {
          return "[circular]";
        }
        seen.add(nextValue);
      }

      return nextValue;
    });
  } catch {
    return "";
  }
};

const buildChatContextString = (context, currentUser) => {
  const payload = {
    summary: buildContextSummaryLines(currentUser),
    ...context,
  };

  return safeStringify(payload) || "{}";
};

export const buildCachedChatContext = async (queryClient) => {
  if (typeof window === "undefined") {
    return "{}";
  }

  const context = {
    localStorage: readStorageSnapshot(window.localStorage),
    sessionStorage: readStorageSnapshot(window.sessionStorage),
    users: [],
  };
  let currentUser = null;

  if (queryClient) {
    const queryData = queryClient
      .getQueryCache()
      .getAll()
      .map((query) => ({
        queryKey: query.queryKey,
        data: query.state?.data ?? null,
        updatedAt: query.state?.dataUpdatedAt ?? null,
      }));

    if (queryData.length > 0) {
      context.reactQuery = queryData;
    }
  }

  const authSnapshot = readAuthFromStorage();

  try {
    const config = authSnapshot?.token
      ? {
          headers: {
            Authorization: `Bearer ${authSnapshot.token}`,
          },
        }
      : undefined;

    const response = await axios.get(USERS_API_URL, config);
    let users = [];

    if (Array.isArray(response.data)) {
      users = response.data;
    } else if (typeof response.data === "string") {
      try {
        const parsed = JSON.parse(response.data);
        if (Array.isArray(parsed)) {
          users = parsed;
        }
      } catch {
        users = [];
      }
    }
    const safeUsers = users.map(toSafeUserForContext).filter(Boolean);

    context.users = safeUsers;

    currentUser = selectCurrentUserForContext(safeUsers, authSnapshot);
    if (currentUser) {
      context.currentUser = currentUser;
    }
  } catch {
    // Ignore users fetch errors for chat context.
  }

  return buildChatContextString(context, currentUser);
};

export const extractChatError = (error) => {
  if (error?.response?.data) {
    const data = error.response.data;
    if (typeof data === "string") return data;
    if (typeof data.detail === "string") return data.detail;
    if (typeof data.message === "string") return data.message;
  }

  return error?.message || "Noget gik galt. Prov igen.";
};
