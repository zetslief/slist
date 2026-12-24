namespace Serv.Mapper;

public static class Mapper
{
    extension (Db.List entity)
    {
        public Dto.List ToDto() => new(entity.Id, entity.Title, entity.CreatedOn);
    }

    extension (Db.Item entity)
    {
        public Dto.Item ToDto() => new(entity.Id, entity.Name, entity.Checked, entity.CreatedOn);
    }

    extension (Dto.NewItem item)
    {
        public Db.Item ToEntity(Db.List list) => new()
        {
            Name = item.Name,
            Checked = false,
            CreatedOn = DateTime.UtcNow,
            LastModified = DateTime.UtcNow,
            List = list
        };
    }
}