import axios from "axios";
import { SEARCH_API_URL } from "../constants/api";
import { toNumberOrUndefined } from "../utils/format";

const sanitizeSearchParams = (params = {}) => {
  const sanitized = {};

  if (params.location && params.location.trim()) {
    sanitized.location = params.location.trim();
  }

  const minPrice = toNumberOrUndefined(params.minPrice);
  if (minPrice !== undefined) {
    sanitized.minPrice = minPrice;
  }

  const maxPrice = toNumberOrUndefined(params.maxPrice);
  if (maxPrice !== undefined) {
    sanitized.maxPrice = maxPrice;
  }

  return sanitized;
};

export const fetchBolig = async ({ queryKey }) => {
  const [, params = {}] = queryKey;
  const searchParams = sanitizeSearchParams(params);
  const response = await axios.get(SEARCH_API_URL, {
    params: searchParams,
  });

  const data = response.data;

  if (!data) {
    return [];
  }

  return Array.isArray(data) ? data : [data];
};
