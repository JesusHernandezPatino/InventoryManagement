using System.Text.RegularExpressions;

namespace Inventory.Web.Services;

public static class ApiErrorTranslator
{
    public static string ToSpanish(string message)
    {
        var notFound = Regex.Match(message, @"^(?<entity>\w+) with key '(?<key>.+)' was not found\.$");
        if (notFound.Success)
            return $"No se encontró {TranslateEntityWithArticle(notFound.Groups["entity"].Value)} con clave '{notFound.Groups["key"].Value}'.";
        var concurrency = Regex.Match(message, @"^(?<entity>\w+) with key '(?<key>.+)' was modified by another process\. Please retry\.$");
        if (concurrency.Success)
            return Capitalize($"{TranslateEntityWithArticle(concurrency.Groups["entity"].Value)} con clave '{concurrency.Groups["key"].Value}' fue modificado por otro proceso. Intenta de nuevo.");
        var insufficientStock = Regex.Match(message, @"^Product (?<id>\d+) has insufficient stock\. Available: (?<available>\d+), requested: (?<requested>\d+)\.$");
        if (insufficientStock.Success)
            return $"El producto {insufficientStock.Groups["id"].Value} no tiene stock suficiente. Disponible: {insufficientStock.Groups["available"].Value}, solicitado: {insufficientStock.Groups["requested"].Value}.";
        var categoryHasProducts = Regex.Match(message, @"^Category '(?<name>.+)' cannot be deleted because it has associated products\.$");
        if (categoryHasProducts.Success)
            return $"La categoría '{categoryHasProducts.Groups["name"].Value}' no se puede eliminar porque tiene productos asociados.";
        var productHasMovements = Regex.Match(message, @"^Product '(?<sku>.+)' cannot be deleted because it has associated inventory movements\.$");
        if (productHasMovements.Success)
            return $"El producto '{productHasMovements.Groups["sku"].Value}' no se puede eliminar porque tiene movimientos de inventario asociados.";

        return message;
    }
    private static string TranslateEntityWithArticle(string entityName) => entityName switch
    {
        "Product" => "el producto",
        "Category" => "la categoría",
        "InventoryMovement" => "el movimiento de inventario",
        _ => entityName,
    };
    private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
}
