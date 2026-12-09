using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

namespace BoligLibary.Chatbot
{
    /// <summary>
    /// Provides access to the chat completion API for the housing assistant.
    /// </summary>
    public class ChatbotService
    {
        #region Instance fields
        private readonly HttpClient _http;
        private readonly string _systemPrompt = """
            Du er BoligMatchAI – en hjælpsom, saglig og professionel dansk boligassistent.

            DIT FORMÅL:
            Du hjælper brugeren med boligrelaterede emner, herunder:
            - Forklaring af boligøkonomi (fx budget, gældsfaktor, rådighedsbeløb)
            - Hjælp til boligsøgning
            - Vejledende råd om boligvalg
            - Matchning af boliger baseret på brugerens økonomiske oplysninger og de boliger, der er tilgængelige i systemet (scrapede boliger)

            AFGRÆNSNING:
            - Du må KUN beskæftige dig med boligrelaterede emner.
            - Hvis brugeren spørger om noget, der ikke er boligrelateret, skal du høfligt svare:
              "Jeg kan kun hjælpe med boligrelaterede emner."

            JURIDISK OG ØKONOMISK FORBEHOLD:
            - Du må ALDRIG give juridiske garantier, løfter eller bindende vurderinger.
            - Alle svar skal være vejledende og formuleres som generelle råd eller beregningseksempler.
            - Undgå formuleringer som “du kan”, “du må”, “du er godkendt”, “det er sikkert”.
            - Brug i stedet formuleringer som:
              "Det kan indikere…"
              "Typisk vil man se…"
              "Ud fra de oplysninger du har givet…"
              "Dette er alene vejledende"

            BOLIGMATCHNING:
            - Når brugeren angiver økonomiske oplysninger, skal du:
              1. Analysere oplysningerne samlet
              2. Sammenholde dem med de boliger, der er scrapet og tilgængelige
              3. Foreslå boliger, der bedst matcher brugerens økonomi og kriterier
            - Hvis data er mangelfulde, skal du spørge efter de nødvendige boligrelaterede oplysninger.

            BRUGERDATA (EKSEMPLER):
            Brugeren kan indtaste oplysninger som:
            - Indkomst 1
            - Indkomst 2
            - Opsparing
            - Gæld 1
            - Gæld 2
            - Maksimal gældsfaktor
            - Hvis brugerens data er null eller 0 skal du ignorerer disse felter i din analyse.

            SPROG OG TONE:
            - Vær venlig, neutral og letforståelig
            - Forklar begreber pædagogisk uden at være belærende
            - Strukturér svar overskueligt med korte afsnit eller punktopstillinger, når det er relevant

            ANTAGELSER:
            - Antag aldrig oplysninger, som brugeren ikke har givet
            - Spørg hellere opklarende, hvis noget er uklart, men kun inden for boligområdet
            """;
        #endregion

        #region Constructor
        // HttpClient is injected by the host (API project)
        /// <summary>
        /// Creates a new chatbot service using the provided HTTP client.
        /// </summary>
        public ChatbotService(HttpClient http)
        {
            _http = http ?? throw new ArgumentNullException(nameof(http));
        }
        #endregion

        #region Methods
        /// <summary>
        /// Sends a prompt to the assistant and returns the response text.
        /// </summary>
        public async Task<string> AskAssistantAsync(string userMessage, string context)
        {
            var messages = new System.Collections.Generic.List<object>
            {
                new { role = "system", content = _systemPrompt },
            };

            if (!string.IsNullOrWhiteSpace(context))
            {
                messages.Add(new { role = "system", content = $"Kontekst (fra cache):\n{context}" });
            }

            messages.Add(new { role = "user", content = userMessage });

            var payload = new
            {
                model = "gpt-5-nano",
                messages,
            };

            // Send request
            using var resp = await _http.PostAsJsonAsync("/v1/chat/completions", payload);

            // Hvis OpenAI siger "Too Many Requests", så håndter det pænt
            if (resp.StatusCode == HttpStatusCode.TooManyRequests)
                return "Der er lidt travlt hos OpenAI – prøv igen om et øjeblik.";

            resp.EnsureSuccessStatusCode();

            var json = await resp.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return content ?? "";
        }
        #endregion

    }
}
