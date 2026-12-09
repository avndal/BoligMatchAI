export const extractApiError = (error) => {
  if (error?.response?.data) {
    const data = error.response.data;
    if (typeof data === "string") return data;
    if (typeof data.detail === "string") return data.detail;
    if (typeof data.message === "string") return data.message;
    if (Array.isArray(data.errors)) return data.errors.join(", ");
    if (typeof data.title === "string") return data.title;
  }

  return (
    error?.message ||
    "Forbindelsen fejlede. Sikr dig at backend kører på https://localhost:7083."
  );
};
