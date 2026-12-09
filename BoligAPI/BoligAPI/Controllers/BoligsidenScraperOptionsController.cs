using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using BoligLibary.Scraping;

namespace BoligAPI.Controllers
{
    [ApiController]
    [Route("api/scraping/boligsiden/options")]
    public class BoligsidenScraperOptionsController : ControllerBase
    {
        #region Instance fields
        private readonly IBoligsidenScraperOptionsStore _store;
        #endregion

        #region Constructor
        public BoligsidenScraperOptionsController(IBoligsidenScraperOptionsStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }
        #endregion

        #region Endpoints
        [HttpGet]
        public ActionResult<BoligsidenScraperOptionsDto> Get()
        {
            return Ok(BoligsidenScraperOptionsDto.FromOptions(_store.Get()));
        }

        [HttpPut]
        public ActionResult<BoligsidenScraperOptionsDto> Put([FromBody] BoligsidenScraperOptionsDto dto)
        {
            if (dto == null)
            {
                return BadRequest("Request body is required.");
            }

            var errors = dto.Validate();
            if (errors.Count > 0)
            {
                return BadRequest(new { errors });
            }

            _store.Set(dto.ToOptions());
            return Ok(BoligsidenScraperOptionsDto.FromOptions(_store.Get()));
        }

        [HttpPost("reset")]
        public ActionResult<BoligsidenScraperOptionsDto> Reset()
        {
            return Ok(BoligsidenScraperOptionsDto.FromOptions(_store.Reset()));
        }
        #endregion
    }

}
