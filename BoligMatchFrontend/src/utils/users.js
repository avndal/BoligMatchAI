import { normalizeString } from "./format";

export const findUserByUsername = (users = [], username) => {
  const normalized = normalizeString(username);
  if (!normalized) return null;

  return (
    users.find((user) => normalizeString(user?.username) === normalized) || null
  );
};

export const toSafeUserForContext = (user) => {
  if (!user || typeof user !== "object") {
    return null;
  }

  return {
    id: user.id ?? null,
    username: user.username ?? "",
    email: user.email ?? "",
    income1: user.income1 ?? null,
    income2: user.income2 ?? null,
    savings: user.savings ?? null,
    debt1: user.debt1 ?? null,
    debt2: user.debt2 ?? null,
    maxDebtFactor: user.maxDebtFactor ?? null,
    minPriceSetting: user.minPriceSetting ?? null,
    maxPriceSetting: user.maxPriceSetting ?? null,
    minM2: user.minM2 ?? null,
    preferredZipCodes: user.preferredZipCodes ?? "",
    createdAt: user.createdAt ?? "",
  };
};

export const selectCurrentUserForContext = (users = [], auth) => {
  if (!auth) {
    return null;
  }

  if (auth.userId !== null && auth.userId !== undefined) {
    const authId = String(auth.userId);
    const matchById =
      users.find((user) => String(user?.id) === authId) || null;
    if (matchById) {
      return matchById;
    }
  }

  if (auth.username) {
    return findUserByUsername(users, auth.username);
  }

  return null;
};
