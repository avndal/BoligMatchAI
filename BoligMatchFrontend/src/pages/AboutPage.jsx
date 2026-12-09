import React from "react";

export default function AboutPage() {
  return (
    <section className="static-page">
      <h2>Om BoligMatch AI</h2>
      <p>
        BoligMatch AI kombinerer markedsdata og maskinlæring for at give dig
        boliger, der rammer dine krav til pris, placering og stemning hurtigere
        end traditionelle portaler.
      </p>
      <ul className="info-list">
        <li>Analyserer boliger fra flere kilder samtidig.</li>
        <li>Forstår dine præferencer gennem spørgsmål og gemte søgninger.</li>
        <li>Forklarer hvert match med tydelige AI-noter.</li>
      </ul>
      <p>
        Start med at gemme dine favoritter på forsiden og brug derefter AI
        chatten for at finpudse søgeresultaterne.
      </p>
    </section>
  );
}
