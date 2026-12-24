using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

using Serv.Db;

namespace Serv.Methods;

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
}