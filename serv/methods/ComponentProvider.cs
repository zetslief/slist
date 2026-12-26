using DoctypeHtml.Parser;

namespace Serv.Methods;

public record PageComponents(string Html, string Css, string Js);
public record SharedComponents(string Css, string Js);
public record FileNotFound(string Path);

public class ComponentProvider
{
    public Result<PageComponents, FileNotFound> GetComponent(string folder)
        => Read(folder, "index.html").Try(out var html, out var error)
            && Read(folder, "styles.css").Try(out var css, out error)
            && Read(folder, "script.js").Try(out var js, out error)
            ? new PageComponents(html, css, js) : error;

    public Result<SharedComponents, FileNotFound> GetSharedComponent()
        => Read("./pages/shared/", "styles.css").Try(out var styles, out var error)
            && Read("./pages/shared", "script.js").Try(out var script, out error)
            ? new SharedComponents(styles, script) : error;


    public string? FindFile(string folder, string name) => File.Exists(Path.Join(folder, name))
        ? Path.Join(folder, name) : null;

    private static Result<string, FileNotFound> Read(string folder, string file) => File.Exists(Path.Join(folder, file))
        ? File.ReadAllText(Path.Join(folder, file))
        : new FileNotFound(Path.Join(folder, file));
}