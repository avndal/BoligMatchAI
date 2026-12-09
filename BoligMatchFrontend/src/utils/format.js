export const toNumberOrUndefined = (value) => {
  if (value === null || value === undefined) {
    return undefined;
  }

  const trimmed = String(value).trim();

  if (trimmed === "") {
    return undefined;
  }

  const numericValue = Number(trimmed);

  return Number.isNaN(numericValue) ? undefined : numericValue;
};

export const toNumberOrZero = (value) => {
  const numericValue = toNumberOrUndefined(value);
  return numericValue === undefined ? 0 : numericValue;
};

export const formatNumber = (value) => {
  if (value === null || value === undefined) return null;
  return new Intl.NumberFormat("da-DK").format(value);
};

export const toInputValue = (value) =>
  value === null || value === undefined ? "" : String(value);

export const normalizeString = (value) => String(value || "").trim().toLowerCase();

export const withPlaceholder = (
  value,
  formatter,
  placeholder = "Ingen data endnu"
) =>
  value === null || value === undefined || value === ""
    ? placeholder
    : formatter
      ? formatter(value)
      : value;

export const formatChatTimestamp = (timestamp) => {
  if (!timestamp) return "";

  try {
    return new Date(timestamp).toLocaleTimeString("da-DK", {
      hour: "2-digit",
      minute: "2-digit",
    });
  } catch {
    return "";
  }
};
