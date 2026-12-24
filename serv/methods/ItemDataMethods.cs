using Serv.Db;
using Serv.Mapper;

using System.Data;
using Microsoft.EntityFrameworkCore;

namespace Serv.Methods;

public static class ItemDataMethods
{
    public async static Task<IResult> GetItemAsync(Guid itemId, SlistDb db)
    {
        var maybeItem = await db.Items.FirstOrDefaultAsync(i => i.Id == itemId);
        return maybeItem is null
            ? Results.NotFound($"Item: '{itemId}' is not found.")
            : Results.Json(maybeItem.ToDto());
    }

    public async static Task<IResult> AppendItemAsync(Dto.NewItem newItem, SlistDb db)
    {
        var maybeList = await db.Lists.FirstOrDefaultAsync(l => l.Id == newItem.ListId);
        if (maybeList is null) return Results.BadRequest($"List {newItem.ListId} not found");
        var newItemEntity = db.Items.Add(newItem.ToEntity(maybeList));
        await db.SaveChangesAsync();
        return Results.Json(newItemEntity.Entity.ToDto());
    }

    public async static Task<IResult> ToggleItemAsync(Guid itemId, SlistDb db)
    {
        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == itemId);
        if (item is null) return Results.BadRequest($"Failed to find item '{itemId}'");
        item.Checked = !item.Checked;
        item.LastModified = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Results.Json(item.ToDto());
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
