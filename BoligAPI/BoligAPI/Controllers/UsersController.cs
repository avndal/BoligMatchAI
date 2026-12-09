using BoligLibary;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using BoligLibary.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;


namespace BoligAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly UserRepository _repository;

        public UsersController(UserRepository repository)
        {
            _repository = repository;
        }

        // ===========================================
        // POST: api/users
        // ===========================================
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public ActionResult<User> Post([FromBody] User user)
        {
            if (user == null)
                return BadRequest("User data missing");

            user.PasswordHash = PasswordHasher.HashPassword(user.PasswordHash);

            try
            {
                var createdUser = _repository.Add(user);
                return CreatedAtAction(nameof(GetAll), new { id = createdUser.Id }, createdUser);

            }
            catch (InvalidOperationException ex)
            {
                return BadRequest($"Error creating user: {ex.Message}");
            }
            catch (Exception ex)
            {
                return BadRequest($"Unexpected error: {ex.Message}");
            }
        }

        //GetAllUsers
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public ActionResult<IEnumerable<User>> GetAll()
        {
            var user = _repository.GetAll();
            if (user == null)
                return NotFound();

            return Ok(user);

        }

        // GetById
        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<User> Get(int id)
        {
            var user = _repository.GetById(id);
            if (user == null)
                return NotFound($"No such member, id: {id}");

            return Ok(user);
        }


        // PUT api/users/5
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [HttpPut("{id}")]
        public ActionResult<User> Put(int id, [FromBody] User user)
        {
            if (user == null || id != user.Id)
                return BadRequest("User data is invalid");
            var existingUser = _repository.GetById(id);
            if (existingUser == null)
                return NotFound($"No such member, id: {id}");
            try
            {
                user.PasswordHash = PasswordHasher.HashPassword(user.PasswordHash);
                var updatedUser = _repository.Update(user);
                return Ok(updatedUser);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error updating user: {ex.Message}");
            }
        }
    }
}