import React from "react";
import { useQuery } from "@tanstack/react-query";
import { fetchBolig } from "../api/bolig";
import {
  formatNumber,
  normalizeString,
  withPlaceholder,
} from "../utils/format";
import { getThumbnail } from "../utils/properties";

export default function PropertyBrowser() {
  const [isGridView, setIsGridView] = React.useState(true);
  const [isFilterPanelOpen, setIsFilterPanelOpen] = React.useState(false);
  const [searchForm, setSearchForm] = React.useState({
    location: "",
    minPrice: "",
    maxPrice: "",
  });
  const [appliedSearch, setAppliedSearch] = React.useState({
    location: "",
    minPrice: "",
    maxPrice: "",
  });
  const [localFilters, setLocalFilters] = React.useState({
    minRooms: "",
    maxRooms: "",
    minSize: "",
    maxSize: "",
    propertyType: "",
    zipCode: "",
  });
  const filterPanelId = React.useId();

  const { data: bolig, isError, isPending } = useQuery({
    queryKey: ["bolig-search", appliedSearch],
    queryFn: fetchBolig,
  });

  const handleSearchSubmit = (event) => {
    event.preventDefault();
    setAppliedSearch({
      location: searchForm.location.trim(),
      minPrice: searchForm.minPrice.trim(),
      maxPrice: searchForm.maxPrice.trim(),
    });
  };

  const rawData = React.useMemo(() => {
    if (!bolig) return [];
    return Array.isArray(bolig) ? bolig : [bolig];
  }, [bolig]);

  const listings = React.useMemo(() => {
    if (!rawData.length) return [];

    const normalizedPropertyType = normalizeString(localFilters.propertyType);
    const zipCodeFilter = localFilters.zipCode.trim();

    return rawData.filter((item) => {
      if (
        localFilters.minRooms &&
        item.numberOfRooms < Number(localFilters.minRooms)
      ) {
        return false;
      }

      if (
        localFilters.maxRooms &&
        item.numberOfRooms > Number(localFilters.maxRooms)
      ) {
        return false;
      }

      if (localFilters.minSize && item.size < Number(localFilters.minSize)) {
        return false;
      }

      if (localFilters.maxSize && item.size > Number(localFilters.maxSize)) {
        return false;
      }

      if (normalizedPropertyType) {
        const itemType = normalizeString(item.propertyType);
        if (!itemType || !itemType.includes(normalizedPropertyType)) {
          return false;
        }
      }

      if (zipCodeFilter) {
        const itemZip = String(item.zipCode || "").trim();
        if (!itemZip || !itemZip.startsWith(zipCodeFilter)) {
          return false;
        }
      }

      return true;
    });
  }, [rawData, localFilters]);

  return (
    <>
      <form className="search-form" onSubmit={handleSearchSubmit}>
        <label className="search-field">
          <span>Lokation</span>
          <input
            type="text"
            placeholder="Fx. Ålborg eller 9000"
            value={searchForm.location}
            onChange={(event) =>
              setSearchForm((prev) => ({
                ...prev,
                location: event.target.value,
              }))
            }
          />
        </label>

        <label className="search-field">
          <span>Min pris</span>
          <input
            type="number"
            placeholder="0"
            value={searchForm.minPrice}
            onChange={(event) =>
              setSearchForm((prev) => ({
                ...prev,
                minPrice: event.target.value,
              }))
            }
          />
        </label>

        <label className="search-field">
          <span>Max pris</span>
          <input
            type="number"
            placeholder="5000000"
            value={searchForm.maxPrice}
            onChange={(event) =>
              setSearchForm((prev) => ({
                ...prev,
                maxPrice: event.target.value,
              }))
            }
          />
        </label>

        <button type="submit" className="primary-link search-submit">
          {isPending ? "Søger..." : "Søg boliger"}
        </button>
      </form>

      <section className="controls-row">
        <div className="filters-group">
          <button
            type="button"
            className={`filter-button ${isFilterPanelOpen ? "active" : ""}`}
            aria-pressed={isFilterPanelOpen}
            aria-expanded={isFilterPanelOpen}
            aria-controls={filterPanelId}
            onClick={() => setIsFilterPanelOpen((prev) => !prev)}
          >
            Filter
          </button>
          <section
            id={filterPanelId}
            className={`filter-panel ${isFilterPanelOpen ? "open" : ""}`}
            aria-hidden={!isFilterPanelOpen}
          >
            <input
              type="number"
              placeholder="Min værelser"
              value={localFilters.minRooms}
              onChange={(e) =>
                setLocalFilters((prev) => ({
                  ...prev,
                  minRooms: e.target.value,
                }))
              }
            />

            <input
              type="number"
              placeholder="Max vaerelser"
              value={localFilters.maxRooms}
              onChange={(e) =>
                setLocalFilters((prev) => ({
                  ...prev,
                  maxRooms: e.target.value,
                }))
              }
            />

            <input
              type="number"
              placeholder="Min m2"
              value={localFilters.minSize}
              onChange={(e) =>
                setLocalFilters((prev) => ({
                  ...prev,
                  minSize: e.target.value,
                }))
              }
            />

            <input
              type="number"
              placeholder="Max m2"
              value={localFilters.maxSize}
              onChange={(e) =>
                setLocalFilters((prev) => ({
                  ...prev,
                  maxSize: e.target.value,
                }))
              }
            />

            <input
              type="text"
              placeholder="Boligtype (fx villa)"
              value={localFilters.propertyType}
              onChange={(e) =>
                setLocalFilters((prev) => ({
                  ...prev,
                  propertyType: e.target.value,
                }))
              }
            />

            <input
              type="text"
              placeholder="Postnummer"
              value={localFilters.zipCode}
              onChange={(e) =>
                setLocalFilters((prev) => ({
                  ...prev,
                  zipCode: e.target.value,
                }))
              }
            />
          </section>
        </div>

        <div className="view-toggle">
          <span>Toggle grid/list</span>
          <button
            type="button"
            aria-pressed={isGridView}
            className="toggle-button"
            onClick={() => setIsGridView((prev) => !prev)}
          >
            <span className={`icon icon-list ${isGridView ? "" : "active"}`} />
            <span className={`icon icon-grid ${isGridView ? "active" : ""}`} />
          </button>
        </div>
      </section>

      {isPending && (
        <div className="status-chip loading">Henter boliger...</div>
      )}

      {isError && (
        <div className="status-chip error">
          Kunne ikke hente boliger. Prøv igen senere.
        </div>
      )}

      {!isPending && !isError && rawData.length > 0 && (
        <div className="status-chip">
          {listings.length === rawData.length
            ? `${rawData.length} bolig${rawData.length !== 1 ? "er" : ""} fundet`
            : `${listings.length} af ${rawData.length} bolig${rawData.length !== 1 ? "er" : ""} (efter filtre)`}
        </div>
      )}

      <section
        className={`cards-rail ${isGridView ? "grid-view" : "list-view"}`}
      >
        {!isPending && !isError && listings.length === 0 && (
          <div className="status-chip muted">Ingen boliger at vise endnu.</div>
        )}

        {listings.map((item, index) => {
          const key =
            item.listingId ||
            item.id ||
            item.url ||
            item.address ||
            `bolig-${index}`;
          const thumbnail = getThumbnail(item.imageUrls);
          const addressLines = (item.address || "")
            .split("\n")
            .map((line) => line.trim())
            .filter(Boolean);

          if (addressLines.length === 0) {
            addressLines.push("Adresse ikke tilgængelig endnu");
          }

          const priceText = withPlaceholder(item.price, (value) =>
            `${formatNumber(value)} kr.`
          );
          const sizeText = withPlaceholder(item.size, (value) =>
            `${formatNumber(value)} m2`
          );
          const roomsText = withPlaceholder(
            item.numberOfRooms,
            (value) => value,
            "Ingen værelser registreret"
          );
          const expensesText = withPlaceholder(
            item.ownerExpenses,
            (value) => `${formatNumber(value)} kr.`,
            "Ingen ejerudgift registreret"
          );
          const zipCodeText = withPlaceholder(
            item.zipCode,
            (value) => value,
            "Ukendt postnummer"
          );
          const propertyTypeText = withPlaceholder(
            item.propertyType,
            (value) => value,
            "Ukendt boligtype"
          );
          const pricePerSqmText = withPlaceholder(
            item.pricePerSquareMeter,
            (value) => `${formatNumber(value)} kr./m2`,
            "Ingen m2 pris registreret"
          );

          return (
            <article className="property-card" key={key}>
              <div className="card-image">
                <img
                  src={thumbnail}
                  alt={item.propertyType || "Bolig Match resultat"}
                />
              </div>

              <div className="card-overlay">
                <div className="overlay-text">
                  <p className="overlay-address">
                    {addressLines.map((line, lineIndex) => (
                      <span key={`${line}-${lineIndex}`}>{line}</span>
                    ))}
                  </p>
                  <p>
                    <strong>Pris:</strong> {priceText}
                  </p>
                  <p>
                    <strong>Pris/m2:</strong> {pricePerSqmText}
                  </p>
                  <p>
                    <strong>Størrelse:</strong> {sizeText}
                  </p>
                  <p>
                    <strong>Værelser:</strong> {roomsText}
                  </p>
                  <p>
                    <strong>Postnummer:</strong> {zipCodeText}
                  </p>
                  <p>
                    <strong>Boligtype:</strong> {propertyTypeText}
                  </p>
                  <p>
                    <strong>Ejerudgift:</strong> {expensesText}
                  </p>
                  {(item.url || item.link) && (
                    <a
                      href={item.url || item.link}
                      target="_blank"
                      rel="noopener noreferrer"
                    >
                      Se boligen
                    </a>
                  )}
                  {!item.url && !item.link && (
                    <span className="placeholder-link">
                      Link deles snart af AI
                    </span>
                  )}
                </div>
              </div>
            </article>
          );
        })}
      </section>
    </>
  );
}
