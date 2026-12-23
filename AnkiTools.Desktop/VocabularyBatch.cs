namespace AnkiTools.Desktop;

using System.ClientModel;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using AnkiTools.Infrastructure.AnkiConnect;

internal enum VocabularyItemStatus { Pending, Ready, Added, GenerationFailed, Duplicate, AddUnknown, NotAdded }

internal sealed class VocabularyBatchItem<TCard>(string word) where TCard : class
{
    public string Word { get; } = word;
    public TCard? Card { get; set; }
    public VocabularyItemStatus Status { get; set; }
    public string? Error { get; set; }
}

internal sealed class VocabularyBatch<TCard> where TCard : class
{
    public List<VocabularyBatchItem<TCard>> Items { get; }
    public VocabularyBatch(IEnumerable<string> words) => Items = words.Select(word => new VocabularyBatchItem<TCard>(word)).ToList();

    public static bool IsExpectedFailure(Exception ex) => ex is InvalidOperationException or ArgumentException or HttpRequestException
        or IOException or JsonException or TaskCanceledException or ClientResultException;

    public async Task GenerateAsync(VocabularyBatchItem<TCard> item, Func<string, Task<TCard>> generate)
    {
        try
        {
            item.Card = await generate(item.Word);
            item.Status = VocabularyItemStatus.Ready;
        }
        catch (Exception ex) when (IsExpectedFailure(ex))
        {
            item.Status = VocabularyItemStatus.GenerationFailed;
            item.Error = ex.Message;
        }
    }

    public async Task AddAsync(VocabularyBatchItem<TCard> item, Func<TCard, Task> add)
    {
        if (item.Status != VocabularyItemStatus.Ready || item.Card is null) throw new InvalidOperationException("La fiche n'est pas prête à être ajoutée.");
        try
        {
            await add(item.Card);
            item.Status = VocabularyItemStatus.Added;
        }
        catch (AnkiConnectException ex) when (ex.AnkiError.Contains("cannot create note because it is a duplicate", StringComparison.OrdinalIgnoreCase))
        {
            item.Status = VocabularyItemStatus.Duplicate;
            item.Error = "Anki a refusé la note comme doublon ; le premier champ peut déjà exister.";
        }
        catch (Exception ex) when (IsExpectedFailure(ex))
        {
            item.Status = VocabularyItemStatus.AddUnknown;
            item.Error = ex.Message;
        }
    }

    public void MarkReadyNotAdded(string reason)
    {
        foreach (var item in Items.Where(item => item.Status == VocabularyItemStatus.Ready))
        {
            item.Status = VocabularyItemStatus.NotAdded;
            item.Error = reason;
        }
    }

    public string FormatReport(string syncStatus)
    {
        var added = Items.Count(item => item.Status == VocabularyItemStatus.Added);
        var text = new StringBuilder($"{added} ajout(s) confirmés sur {Items.Count}.\n\n");
        AppendGroup(text, VocabularyItemStatus.Added, "Ajoutés");
        AppendGroup(text, VocabularyItemStatus.GenerationFailed, "Non ajoutés : échec de génération");
        AppendGroup(text, VocabularyItemStatus.Duplicate, "Non ajoutés : doublons refusés par Anki");
        AppendGroup(text, VocabularyItemStatus.AddUnknown, "Résultat incertain : vérifiez Anki avant de réessayer");
        AppendGroup(text, VocabularyItemStatus.NotAdded, "Non ajoutés");
        text.AppendLine(syncStatus);
        return text.ToString();
    }

    private void AppendGroup(StringBuilder text, VocabularyItemStatus status, string heading)
    {
        var items = Items.Where(item => item.Status == status).ToArray();
        if (items.Length == 0) return;
        text.AppendLine($"{heading} ({items.Length}) :");
        foreach (var item in items) text.AppendLine($"• {item.Word}" + (item.Error is null ? "" : $" — {item.Error}"));
        text.AppendLine();
    }
}
