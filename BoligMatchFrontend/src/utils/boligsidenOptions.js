import { toInputValue, toNumberOrZero } from "./format";

export const BOLIGTYPE_OPTIONS = [
  { value: "", label: "Vælg boligtype..." },
  { value: "/tilsalg/villa", label: "Villa" },
  { value: "/tilsalg/ejerlejlighed", label: "Ejerlejlighed" },
  { value: "/tilsalg/raekkehus", label: "Rækkehus" },
  { value: "/tilsalg/fritidsbolig", label: "Fritidsbolig" },
  { value: "/tilsalg/andelsbolig", label: "Andelsbolig" },
  { value: "/tilsalg/landejendom", label: "Landejendom" },
  { value: "/tilsalg/helaarsgrund", label: "Helårsgrund" },
  { value: "/tilsalg/villalejlighed", label: "Villalejlighed" },
  { value: "/tilsalg/fritidsgrund", label: "Fritidsgrund" },
  { value: "/tilsalg/husbaad", label: "Husbåd" },
];

export const BOLIGSIDEN_SELECTOR_FIELDS = [
  { key: "searchCardSelector", label: "searchCardSelector" },
  { key: "searchInputSelector", label: "searchInputSelector" },
  { key: "addressSelector", label: "addressSelector" },
  { key: "priceSelector", label: "priceSelector" },
  { key: "sizeSelector", label: "sizeSelector" },
  { key: "roomsSelector", label: "roomsSelector" },
  { key: "ownerExpensesSelector", label: "ownerExpensesSelector" },
  { key: "cardUrlSelector", label: "cardUrlSelector" },
  { key: "cardImageSelector", label: "cardImageSelector" },
  { key: "zipSelector", label: "zipSelector" },
  { key: "detailAddressSelector", label: "detailAddressSelector" },
  { key: "detailPriceSelector", label: "detailPriceSelector" },
  { key: "detailSizeSelector", label: "detailSizeSelector" },
  { key: "detailRoomsSelector", label: "detailRoomsSelector" },
  {
    key: "detailOwnerExpensesSelector",
    label: "detailOwnerExpensesSelector",
  },
  {
    key: "detailEnergyLabelSelector",
    label: "detailEnergyLabelSelector",
  },
  { key: "detailYearBuiltSelector", label: "detailYearBuiltSelector" },
  { key: "detailRealtorSelector", label: "detailRealtorSelector" },
  { key: "detailImageSelector", label: "detailImageSelector" },
];

const readBoolean = (value, fallback = false) =>
  typeof value === "boolean" ? value : fallback;

export const createBoligsidenOptionsForm = (options) => {
  const data = options && typeof options === "object" ? options : {};
  const selectors =
    data.selectors && typeof data.selectors === "object" ? data.selectors : {};

  const selectorValues = Object.fromEntries(
    BOLIGSIDEN_SELECTOR_FIELDS.map(({ key }) => [
      key,
      typeof selectors?.[key] === "string" ? selectors[key] : "",
    ])
  );

  return {
    baseUrl: typeof data.baseUrl === "string" ? data.baseUrl : "",
    searchPath: typeof data.searchPath === "string" ? data.searchPath : "",
    headless: readBoolean(data.headless, true),
    defaultTimeoutSeconds: toInputValue(data.defaultTimeoutSeconds ?? 0),
    postNavigationDelayMs: toInputValue(data.postNavigationDelayMs ?? 0),
    searchResultsReadyTimeoutSeconds: toInputValue(
      data.searchResultsReadyTimeoutSeconds ?? 0
    ),
    allowUiFilterFallback: readBoolean(data.allowUiFilterFallback, true),
    allowInteractiveChallengeSolve: readBoolean(
      data.allowInteractiveChallengeSolve,
      true
    ),
    interactiveChallengeSolveTimeoutSeconds: toInputValue(
      data.interactiveChallengeSolveTimeoutSeconds ?? 0
    ),
    enableCaching: readBoolean(data.enableCaching, true),
    cacheSearchResults: readBoolean(data.cacheSearchResults, true),
    cachePropertyDetails: readBoolean(data.cachePropertyDetails, true),
    cacheDurationMinutes: toInputValue(data.cacheDurationMinutes ?? 0),
    cacheMaxEntries: toInputValue(data.cacheMaxEntries ?? 0),
    cacheDirectory:
      typeof data.cacheDirectory === "string" ? data.cacheDirectory : "",
    selectors: selectorValues,
  };
};

export const buildBoligsidenOptionsPayload = (form) => {
  const data = form && typeof form === "object" ? form : {};
  const selectors =
    data.selectors && typeof data.selectors === "object" ? data.selectors : {};

  const selectorsPayload = Object.fromEntries(
    BOLIGSIDEN_SELECTOR_FIELDS.map(({ key }) => [
      key,
      String(selectors?.[key] ?? "").trim(),
    ])
  );

  return {
    baseUrl: String(data.baseUrl ?? "").trim(),
    searchPath: String(data.searchPath ?? "").trim(),
    headless: Boolean(data.headless),
    defaultTimeoutSeconds: toNumberOrZero(data.defaultTimeoutSeconds),
    postNavigationDelayMs: toNumberOrZero(data.postNavigationDelayMs),
    searchResultsReadyTimeoutSeconds: toNumberOrZero(
      data.searchResultsReadyTimeoutSeconds
    ),
    allowUiFilterFallback: Boolean(data.allowUiFilterFallback),
    allowInteractiveChallengeSolve: Boolean(data.allowInteractiveChallengeSolve),
    interactiveChallengeSolveTimeoutSeconds: toNumberOrZero(
      data.interactiveChallengeSolveTimeoutSeconds
    ),
    enableCaching: Boolean(data.enableCaching),
    cacheSearchResults: Boolean(data.cacheSearchResults),
    cachePropertyDetails: Boolean(data.cachePropertyDetails),
    cacheDurationMinutes: toNumberOrZero(data.cacheDurationMinutes),
    cacheMaxEntries: toNumberOrZero(data.cacheMaxEntries),
    cacheDirectory: String(data.cacheDirectory ?? "").trim(),
    selectors: selectorsPayload,
  };
};
