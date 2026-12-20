using AddisEats.Api.Data;
using AddisEats.Api.Models;
using AddisEats.Api.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class FilesController(IFileStorage storage, AddisEatsStore store) : ControllerBase
{
    [HttpPost("menu-items/{id:int}/photo")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadMenuPhoto(int id, IFormFile file)
    {
        if (file.Length is <= 0 or > 5 * 1024 * 1024)
            return BadRequest(new Error("INVALID_FILE", "File must be 1–5 MB."));
        var allowed = new[] { ".jpg", ".jpeg", ".png" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowed.Contains(extension) || file.ContentType is not ("image/jpeg" or "image/png"))
            return BadRequest(new Error("INVALID_FILE_TYPE", "Only JPEG and PNG files are allowed."));

        await using var stream = file.OpenReadStream();
        var header = new byte[8];
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length));
        if (read < header.Length)
            return BadRequest(new Error("INVALID_FILE", "File is too small to contain an image signature."));
        stream.Position = 0;
        var jpeg = header[0] == 0xFF && header[1] == 0xD8;
        var png = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
        if (!jpeg && !png)
            return BadRequest(new Error("INVALID_FILE_SIGNATURE", "File signature does not match the declared image."));

        var path = await storage.SaveAsync(stream, file.FileName, file.ContentType, HttpContext.RequestAborted);
        var menu = store.Menus.FirstOrDefault(x => x.Id == id);
        if (menu is null)
            return NotFound(new Error("MENU_ITEM_NOT_FOUND", "Menu item was not found."));
        menu.PhotoPath = path;
        return StatusCode(StatusCodes.Status201Created, new { path });
    }
}
