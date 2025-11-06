using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentManagementApp.Models;
using System.Data;
using Microsoft.Data.SqlClient;

namespace StudentManagementApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StudentsController : ControllerBase
    {
        private readonly StudentContext _context;

        public StudentsController(StudentContext context)
        {
            _context = context;
        }

        // ============================================================
        // GET: api/students  → Get all students
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> GetStudents()
        {
            try
            {
                var students = await _context.Students
                    .FromSqlRaw("EXEC dbo.sp_GetStudents")
                    .AsNoTracking()
                    .ToListAsync();

                return Ok(students);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error fetching students.", detail = ex.Message });
            }
        }

        // ============================================================
        // GET: api/students/{id}  → Get a single student
        // ============================================================
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetStudent(int id)
        {
            try
            {
                var idParam = new SqlParameter("@Id", id);

                // ✅ Use ToListAsync() to avoid non-composable SQL issues
                var studentList = await _context.Students
                    .FromSqlRaw("EXEC dbo.sp_GetStudentById @Id", idParam)
                    .AsNoTracking()
                    .ToListAsync();

                var student = studentList.FirstOrDefault();

                if (student == null)
                    return NotFound(new { message = $"Student with ID {id} not found." });

                return Ok(student);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error fetching the student.", detail = ex.Message });
            }
        }

        // ============================================================
        // POST: api/students  → Create a new student
        // ============================================================
        [HttpPost]
        public async Task<IActionResult> CreateStudent([FromBody] StudentCreateDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                int newId = 0;
                var connection = _context.Database.GetDbConnection();

                await using (var command = connection.CreateCommand())
                {
                    command.CommandText = "dbo.sp_CreateStudent";
                    command.CommandType = CommandType.StoredProcedure;

                    command.Parameters.Add(new SqlParameter("@Name", dto.Name));
                    command.Parameters.Add(new SqlParameter("@Age", dto.Age));
                    command.Parameters.Add(new SqlParameter("@Grade", (object?)dto.Grade ?? DBNull.Value));

                    if (connection.State == ConnectionState.Closed)
                        await connection.OpenAsync();

                    await using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                            newId = reader.GetInt32(0);
                    }
                }

                // ✅ Fetch newly created student record
                var idParam = new SqlParameter("@Id", newId);
                var studentList = await _context.Students
                    .FromSqlRaw("EXEC dbo.sp_GetStudentById @Id", idParam)
                    .ToListAsync();
                var createdStudent = studentList.FirstOrDefault();

                if (createdStudent == null)
                {
                    createdStudent = new Student
                    {
                        Id = newId,
                        Name = dto.Name,
                        Age = dto.Age,
                        Grade = dto.Grade,
                        CreatedAt = DateTime.UtcNow
                    };
                }

                return CreatedAtAction(nameof(GetStudent), new { id = newId }, createdStudent);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error creating student.", detail = ex.Message });
            }
        }

        // ============================================================
        // PUT: api/students/{id}  → Update an existing student
        // ============================================================
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateStudent(int id, [FromBody] StudentCreateDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var exists = await _context.Students.AnyAsync(s => s.Id == id);
                if (!exists)
                    return NotFound(new { message = $"Student with ID {id} not found." });

                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC dbo.sp_UpdateStudent @Id, @Name, @Age, @Grade",
                    new SqlParameter("@Id", id),
                    new SqlParameter("@Name", dto.Name),
                    new SqlParameter("@Age", dto.Age),
                    new SqlParameter("@Grade", (object?)dto.Grade ?? DBNull.Value)
                );

                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error updating student.", detail = ex.Message });
            }
        }

        // ============================================================
        // DELETE: api/students/{id}  → Delete a student
        // ============================================================
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteStudent(int id)
        {
            try
            {
                var exists = await _context.Students.AnyAsync(s => s.Id == id);
                if (!exists)
                    return NotFound(new { message = $"Student with ID {id} not found." });

                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC dbo.sp_DeleteStudent @Id",
                    new SqlParameter("@Id", id)
                );

                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error deleting student.", detail = ex.Message });
            }
        }
    }

    // ============================================================
    // DTO: for validation when creating/updating a student
    // ============================================================
    public class StudentCreateDto
    {
        [System.ComponentModel.DataAnnotations.Required]
        public string Name { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Range(1, 200)]
        public int Age { get; set; }

        public string? Grade { get; set; }
    }
}
