using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using WcpBackend.Data;
using WcpBackend.Models;

namespace WcpBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LogsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public LogsController(AppDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<IActionResult> GetLogs()
        {
            var logs = await _context.RainLogs
                                     .OrderByDescending(l => l.Id)
                                     .Take(50)
                                     .ToListAsync();

            return Ok(logs);
        }

        
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteLog(int id)
        {
            var log = await _context.RainLogs.FindAsync(id);
            if (log == null)
            {
                return NotFound(); 
            }

            _context.RainLogs.Remove(log);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Data berhasil dihapus" });
        }

    }
}