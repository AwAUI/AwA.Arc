using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A message an <see cref="AiTranslate"/> plays without a translator, from data you give it: the text, its byline,
/// the model credited, and translations made ahead of time. 1:1 port of official <c>TKCode.Arc.AiTranslateSimulation</c>.
/// </summary>
public sealed class AiTranslateSimulation
{
    /// <summary>The message, in its original language.</summary>
    public string? Text { get; set; }

    /// <summary>The language of <see cref="Text"/>; null detects it from the text and the chip reads Detected.</summary>
    public AiTranslateLanguage? SourceLanguage { get; set; }

    /// <summary>The translations streamed when a language is picked. A language that is missing shows the failure.</summary>
    public IReadOnlyDictionary<AiTranslateLanguage, string>? Translations { get; set; }

    /// <summary>Who wrote the message, shown in the byline; null shows no byline.</summary>
    public AiTranslateAuthor? Author { get; set; }

    /// <summary>Shown after the author's role, for example "14:22" or "Oct 27, 09:14".</summary>
    public string? Timestamp { get; set; }

    /// <summary>The model credited in the status line (its idle label), when the card has no <see cref="AiTranslate.ModelName"/>.</summary>
    public string? ModelName { get; set; }

    /// <summary>
    /// The languages the self-playing tour picks in turn before it shows the original again, and loops.
    /// Null tours every language that has a translation, in the picker's order.
    /// </summary>
    public IReadOnlyList<AiTranslateLanguage>? Tour { get; set; }

    /// <summary>The ready translation for <paramref name="language"/>, or null.</summary>
    internal string? Translation(AiTranslateLanguage language) =>
        Translations is { } translations && translations.TryGetValue(language, out var text) ? text : null;

    /// <summary>Creates the default built-in release-window message simulation with all six languages.</summary>
    public static AiTranslateSimulation CreateDefault() => new()
    {
        Text = DefaultTranslations[AiTranslateLanguage.English],
        SourceLanguage = null, // Auto-detected ("Detected · English")
        Author = new AiTranslateAuthor { Name = "Kenji Sato", Role = "Release Lead" },
        Timestamp = "14:22",
        ModelName = "Arc Translate · Sonnet",
        Translations = DefaultTranslations,
        Tour = [AiTranslateLanguage.German, AiTranslateLanguage.Japanese, AiTranslateLanguage.French],
    };

    /// <summary>Creates a French-original multi-sentence simulation showcasing auto-detection and height spring.</summary>
    public static AiTranslateSimulation CreateFrenchMultiSentence() => new()
    {
        Text = "Nous avons déployé la version 4.2 sur le cluster de Francfort ce matin. Les temps de réponse ont chuté de 38 % dès la première heure. Merci à toute l'équipe pour le suivi en direct.",
        SourceLanguage = null,
        Author = new AiTranslateAuthor { Name = "Camille Laurent", Role = "Staff SRE" },
        Timestamp = "Oct 27, 09:14",
        ModelName = "Arc Translate · Sonnet",
        Translations = new Dictionary<AiTranslateLanguage, string>
        {
            [AiTranslateLanguage.English] = "We deployed version 4.2 to the Frankfurt cluster this morning. Response times dropped by 38% within the first hour. Thanks to the entire team for monitoring the rollout live.",
            [AiTranslateLanguage.German] = "Wir haben Version 4.2 heute Morgen im Frankfurter Cluster ausgerollt. Die Antwortzeiten sind bereits in der ersten Stunde um 38 % gesunken. Vielen Dank an das gesamte Team für die Live-Überwachung.",
            [AiTranslateLanguage.Spanish] = "Desplegamos la versión 4.2 en el clúster de Fráncfort esta mañana. Los tiempos de respuesta bajaron un 38 % en la primera hora. Gracias a todo el equipo por el seguimiento en vivo.",
            [AiTranslateLanguage.Japanese] = "今朝、フランクフルトクラスターにバージョン4.2をデプロイしました。最初の1時間で応答時間が38%短縮されました。ライブ監視してくれたチーム全員に感謝します。",
            [AiTranslateLanguage.Portuguese] = "Implantamos a versão 4.2 no cluster de Frankfurt esta manhã. Os tempos de resposta caíram 38% na primeira hora. Obrigado a toda a equipe pelo acompanhamento ao vivo.",
        },
        Tour = [AiTranslateLanguage.English, AiTranslateLanguage.Japanese, AiTranslateLanguage.German],
    };

    internal static readonly IReadOnlyDictionary<AiTranslateLanguage, string> DefaultTranslations =
        new Dictionary<AiTranslateLanguage, string>
        {
            [AiTranslateLanguage.English] = "We moved the release window to Tuesday at 09:00 UTC so the Tokyo and Berlin teams can monitor the first canary cohort together.",
            [AiTranslateLanguage.German] = "Wir haben das Release-Fenster auf Dienstag um 09:00 UTC verschoben, damit die Teams in Tokio und Berlin die erste Canary-Kohorte gemeinsam überwachen können.",
            [AiTranslateLanguage.French] = "Nous avons déplacé la fenêtre de mise en production à mardi 09h00 UTC afin que les équipes de Tokyo et Berlin puissent surveiller ensemble la première cohorte canari.",
            [AiTranslateLanguage.Spanish] = "Movimos la ventana de lanzamiento al martes a las 09:00 UTC para que los equipos de Tokio y Berlín puedan supervisar juntos el primer grupo canario.",
            [AiTranslateLanguage.Japanese] = "東京とベルリンのチームが最初のカナリアコホートを一緒に監視できるよう、リリース時間を火曜日の09:00 UTCに変更しました。",
            [AiTranslateLanguage.Portuguese] = "Movemos a janela de lançamento para terça-feira às 09:00 UTC para que as equipes de Tóquio e Berlim possam monitorar juntas o primeiro grupo canário.",
        };
}
