// ============================================================
// dotnet-access-control-api
// A sample RESTful API for building access control management
// Stack: ASP.NET Core 8, Entity Framework Core, SQL Server
// ============================================================

// --- Program.cs ---

using AccessControlApi.Data;
using AccessControlApi.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IAccessCardService, AccessCardService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();


// --- Models/AccessCard.cs ---

namespace AccessControlApi.Models
{
    public class AccessCard
    {
        public int Id { get; set; }
        public string CardNumber { get; set; } = string.Empty;
        public string HolderName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public AccessLevel Level { get; set; } = AccessLevel.Standard;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? DeactivatedAt { get; set; }
    }

    public enum AccessLevel
    {
        Standard = 1,
        Elevated = 2,
        Admin = 3
    }
}


// --- Data/AppDbContext.cs ---

using AccessControlApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AccessControlApi.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<AccessCard> AccessCards => Set<AccessCard>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AccessCard>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.CardNumber).IsRequired().HasMaxLength(50);
                entity.Property(e => e.HolderName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(150);
                entity.HasIndex(e => e.CardNumber).IsUnique();
            });
        }
    }
}


// --- Services/IAccessCardService.cs ---

using AccessControlApi.Models;

namespace AccessControlApi.Services
{
    public interface IAccessCardService
    {
        Task<IEnumerable<AccessCard>> GetAllAsync();
        Task<AccessCard?> GetByIdAsync(int id);
        Task<AccessCard> CreateAsync(AccessCard card);
        Task<bool> UpdateAsync(int id, AccessCard card);
        Task<bool> DeactivateAsync(int id);
    }
}


// --- Services/AccessCardService.cs ---

using AccessControlApi.Data;
using AccessControlApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AccessControlApi.Services
{
    public class AccessCardService : IAccessCardService
    {
        private readonly AppDbContext _context;

        public AccessCardService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<AccessCard>> GetAllAsync()
        {
            return await _context.AccessCards
                .Where(c => c.IsActive)
                .OrderBy(c => c.HolderName)
                .ToListAsync();
        }

        public async Task<AccessCard?> GetByIdAsync(int id)
        {
            return await _context.AccessCards.FindAsync(id);
        }

        public async Task<AccessCard> CreateAsync(AccessCard card)
        {
            card.CreatedAt = DateTime.UtcNow;
            _context.AccessCards.Add(card);
            await _context.SaveChangesAsync();
            return card;
        }

        public async Task<bool> UpdateAsync(int id, AccessCard updated)
        {
            var existing = await _context.AccessCards.FindAsync(id);
            if (existing is null) return false;

            existing.HolderName = updated.HolderName;
            existing.Email = updated.Email;
            existing.Level = updated.Level;
            existing.IsActive = updated.IsActive;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeactivateAsync(int id)
        {
            var card = await _context.AccessCards.FindAsync(id);
            if (card is null) return false;

            card.IsActive = false;
            card.DeactivatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}


// --- Controllers/AccessCardsController.cs ---

using AccessControlApi.Models;
using AccessControlApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AccessControlApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccessCardsController : ControllerBase
    {
        private readonly IAccessCardService _service;
        private readonly ILogger<AccessCardsController> _logger;

        public AccessCardsController(IAccessCardService service, ILogger<AccessCardsController> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <summary>Gets all active access cards.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<AccessCard>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll()
        {
            var cards = await _service.GetAllAsync();
            return Ok(cards);
        }

        /// <summary>Gets a single access card by ID.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(AccessCard), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(int id)
        {
            var card = await _service.GetByIdAsync(id);
            if (card is null)
            {
                _logger.LogWarning("Access card {Id} not found.", id);
                return NotFound(new { message = $"Access card {id} not found." });
            }
            return Ok(card);
        }

        /// <summary>Creates a new access card.</summary>
        [HttpPost]
        [ProducesResponseType(typeof(AccessCard), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Create([FromBody] AccessCard card)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var created = await _service.CreateAsync(card);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        /// <summary>Updates an existing access card.</summary>
        [HttpPut("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Update(int id, [FromBody] AccessCard card)
        {
            var updated = await _service.UpdateAsync(id, card);
            if (!updated) return NotFound(new { message = $"Access card {id} not found." });
            return NoContent();
        }

        /// <summary>Deactivates an access card (soft delete).</summary>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Deactivate(int id)
        {
            var deactivated = await _service.DeactivateAsync(id);
            if (!deactivated) return NotFound(new { message = $"Access card {id} not found." });
            return NoContent();
        }
    }
}
