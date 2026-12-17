using System.Data;
using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;

using Microsoft.AspNetCore.Authentication.Cookies;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Serv.Db;

namespace Serv.DataMethods;

public static class DataMethods
{
    public static async Task<IResult> RegisterAsync([FromForm] Dto.AuthUser user, SlistDb db, IPasswordHasher<User> hasher, HttpContext ctx)
    {
        var hash = hasher.HashPassword(new() { Login = "", PasswordHash = "" }, user.Password); // user is not needed here, as not used by default implemetaiton.
        var createdUser = db.Users.Add(new() { Login = user.Login, PasswordHash = hash });
        await db.SaveChangesAsync();
        var identity = new ClaimsIdentity([new("login", user.Login)], CookieAuthenticationDefaults.AuthenticationScheme);
        await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new(identity));
        return Results.RedirectToRoute("home");
    }

    public static async Task<IResult> LoginAsync([FromForm] Dto.AuthUser user, SlistDb db, IPasswordHasher<User> hasher, HttpContext ctx)
    {
        var existingUser = await db.Users.FirstOrDefaultAsync(u => u.Login == user.Login);
        if (existingUser is null) return Results.BadRequest("Unknown user");
        var verificationResult = hasher.VerifyHashedPassword(existingUser, existingUser.PasswordHash, user.Password);
        switch (verificationResult)
        {
            case PasswordVerificationResult.Success:
                var identity = new ClaimsIdentity([new("login", user.Login)], CookieAuthenticationDefaults.AuthenticationScheme);
                await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new(identity));
                return Results.RedirectToRoute("home");
            case PasswordVerificationResult.SuccessRehashNeeded: throw new NotImplementedException("Rehashing is needed but not supported.");
            case PasswordVerificationResult.Failed: return Results.Forbid();
            default: 
                throw new NotImplementedException($"Password verification result {verificationResult} is not supported.");
        }
    }
}

public static class ListDataMethods
{
    public async static Task<IResult> CreateAsync(Dto.NewList newList, ClaimsPrincipal principal, SlistDb db)
    {
        var maybeLogin = principal.FindFirstValue("login");
        if (string.IsNullOrEmpty(maybeLogin)) return Results.Forbid();
        var maybeUser = await db.Users.FirstOrDefaultAsync(u => u.Login == maybeLogin);
        if (maybeUser is null) return Results.BadRequest();
        var newListEntity = db.Lists.Add(new() { User = maybeUser, Title = newList.Title, CreatedOn = DateTime.UtcNow, LastModified = DateTime.UtcNow });
        await db.SaveChangesAsync();
        return Results.Json<Dto.List>(new(newListEntity.Entity.Id, newListEntity.Entity.Title, newListEntity.Entity.CreatedOn));
    }

    public async static Task<IResult> RenameListAsync(Guid listId, Dto.ListUpdate listUpdate, SlistDb db)
    {
        var list = await db.Lists.FirstOrDefaultAsync(l => l.Id == listId); 
        if (list is null) return Results.BadRequest($"Cannot find list with id '{listId}'");
        list.Title = listUpdate.Name;
        list.LastModified = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Results.Json<Dto.List>(new(list.Id, list.Title, list.CreatedOn));
    }

    public async static Task<IResult> DeleteListAsync(Guid listId, SlistDb db)
    {
        var count = await db.Lists.Where(l => l.Id == listId).ExecuteDeleteAsync();
        return count switch
        {
            0 => Results.BadRequest($"List not found: {listId}"),
            1 => Results.Ok(),
            var other => Results.InternalServerError($"Attempt to delete list '{listId}' removed {other} lists."),
        };
    }

    public async static Task<IResult> GetItemAsync(Guid itemId, SlistDb db)
    {
        var maybeItem = await db.Items.FirstOrDefaultAsync(i => i.Id == itemId);
        return maybeItem is null
            ? Results.NotFound($"Item: '{itemId}' is not found.")
            : Results.Json<Dto.Item>(new(maybeItem.Id, maybeItem.Name, maybeItem.Checked, maybeItem.CreatedOn));
    }

    public async static Task<IResult> AppendItemAsync(Dto.NewItem newItem, SlistDb db)
    {
        var maybeList = await db.Lists.FirstOrDefaultAsync(l => l.Id == newItem.ListId);
        if (maybeList is null) return Results.BadRequest($"List {newItem.ListId} not found");
        var newItemEntity = db.Items.Add(new()
        {
            Name = newItem.Name,
            Checked = false,
            CreatedOn = DateTime.UtcNow,
            LastModified = DateTime.UtcNow,
            List = maybeList
        });
        await db.SaveChangesAsync();
        return Results.Json<Dto.Item>(new(newItemEntity.Entity.Id, newItemEntity.Entity.Name, newItemEntity.Entity.Checked, newItemEntity.Entity.CreatedOn));
    }

    public async static Task<IResult> ToggleItemAsync(Guid itemId, SlistDb db)
    {
        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == itemId);
        if (item is null) return Results.BadRequest($"Failed to find item '{itemId}'");
        item.Checked = !item.Checked;
        item.LastModified = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Results.Json<Dto.Item>(new(item.Id, item.Name, item.Checked, item.CreatedOn));
    }

    public async static Task<IResult> UpdateItemAsync(Guid itemId, Dto.ItemUpdate update, SlistDb db)
    {
        var maybeItem = await db.Items.FirstOrDefaultAsync(i => i.Id == itemId);   
        if (maybeItem is null) return Results.BadRequest($"Item not found: '{itemId}'");
        maybeItem.Name = update.Name;
        maybeItem.LastModified = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Results.Ok();
    }

    public async static Task<IResult> DeleteItemAsync(Guid itemId, SlistDb db)
    {
        var deleted = await db.Items.Where(i => i.Id == itemId).ExecuteDeleteAsync();
        return deleted switch
        {
            0 => Results.NotFound(),
            1 => Results.Json<Dto.DeletedItem>(new(itemId)),
            _ => Results.InternalServerError($"Deleted {deleted} item while trying to delete `{itemId}`"),
        };
    }
}