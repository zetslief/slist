using System.Data;
using System.Security.Claims;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using Serv.Db;
using Serv.Mapper;

namespace Serv.Methods;

public static class ListDataMethods
{
    public async static Task<Results<JsonHttpResult<Dto.List>, ForbidHttpResult, BadRequest>> CreateAsync(
        Dto.NewList newList, ClaimsPrincipal principal, SlistDb db)
    {
        var maybeLogin = principal.FindFirstValue("login");
        if (string.IsNullOrEmpty(maybeLogin)) return TypedResults.Forbid();
        var maybeUser = await db.Users.FirstOrDefaultAsync(u => u.Login == maybeLogin);
        if (maybeUser is null) return TypedResults.BadRequest();
        var newListEntity = db.Lists.Add(new() { User = maybeUser, Title = newList.Title, CreatedOn = DateTime.UtcNow, LastModified = DateTime.UtcNow });
        await db.SaveChangesAsync();
        return TypedResults.Json(newListEntity.Entity.ToDto());
    }

    public async static Task<Results<JsonHttpResult<Dto.List>, BadRequest<string>>> RenameListAsync(
        Guid listId, Dto.ListUpdate listUpdate, SlistDb db)
    {
        var list = await db.Lists.FirstOrDefaultAsync(l => l.Id == listId); 
        if (list is null) return TypedResults.BadRequest($"Cannot find list with id '{listId}'");
        list.Title = listUpdate.Name;
        list.LastModified = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return TypedResults.Json(list.ToDto());
    }

    public async static Task<Results<Ok, BadRequest<string>, InternalServerError<string>>> DeleteListAsync(
        Guid listId, SlistDb db)
    {
        var count = await db.Lists.Where(l => l.Id == listId).ExecuteDeleteAsync();
        return count switch
        {
            0 => TypedResults.BadRequest($"List not found: {listId}"),
            1 => TypedResults.Ok(),
            var other => TypedResults.InternalServerError($"Attempt to delete list '{listId}' removed {other} lists."),
        };
    }
}