using System;
using System.Collections.Generic;
using System.Linq;

namespace UmiguriTools
{
    /// <summary>A text that is rendered in the language active when it is shown.</summary>
    public class Msg
    {
        public readonly string Key;
        public readonly object[] Args;
        public Msg(string key, params object[] args) { Key = key; Args = args; }
        public override string ToString() { return L.T(Key, Args); }
    }

    /// <summary>All UI texts. To add a language, append it to Codes and Names and to every entry.</summary>
    public static class L
    {
        public static readonly string[] Codes = { "en", "ja", "de", "ko", "zh", "fr" };
        public static readonly string[] Names = { "English", "日本語 (Japanese)", "Deutsch (German)", "한국어 (Korean)", "简体中文 (Chinese)", "Français (French)" };
        public static int Current;

        public static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>();

        public static void Use(string code)
        {
            Current = Math.Max(0, Array.IndexOf(Codes, code));
        }

        public static string T(string key, params object[] args)
        {
            string s = Table[key][Current];
            return args.Length == 0 ? s : string.Format(s, args);
        }

        static void A(string key, params string[] texts) { Table.Add(key, texts); }

        static L()
        {
            // window
            A("game", "Game:", "ゲーム:", "Spiel:", "게임:", "游戏:", "Jeu :");
            A("browse", "Choose folder…", "フォルダーを選択…", "Ordner wählen…", "폴더 선택…", "选择文件夹…", "Choisir un dossier…");
            A("drives", "Search all drives", "全ドライブを検索", "Alle Laufwerke durchsuchen", "모든 드라이브 검색", "搜索所有磁盘", "Chercher sur tous les disques");
            A("rescan", "Scan again", "再スキャン", "Neu scannen", "다시 스캔", "重新扫描", "Analyser à nouveau");
            A("show", "Show:", "表示:", "Anzeigen:", "표시:", "显示:", "Afficher :");
            A("find", "Search:", "検索:", "Suche:", "검색:", "搜索:", "Recherche :");
            A("all", "Check all", "すべて選択", "Alle an", "모두 선택", "全选", "Tout cocher");
            A("none", "Uncheck all", "すべて解除", "Alle aus", "모두 해제", "全不选", "Tout décocher");
            A("cancel", "Cancel search", "検索を中止", "Suche abbrechen", "검색 취소", "取消搜索", "Annuler la recherche");
            A("open", "Open folder", "フォルダーを開く", "Ordner öffnen", "폴더 열기", "打开文件夹", "Ouvrir le dossier");
            A("undo", "Undo", "元に戻す", "Rückgängig", "실행 취소", "撤销", "Annuler");

            // filters
            A("filter.all", "All", "すべて", "Alle", "전체", "全部", "Tous");
            A("filter.map", "Mappable", "難易度修正可", "Mappbar", "난이도 수정 가능", "可修正难度", "Difficulté à corriger");
            A("filter.repair", "Repairable", "修復可能", "Reparierbar", "복구 가능", "可修复", "Réparables");
            A("filter.broken", "Broken", "破損", "Kaputt", "손상됨", "已损坏", "Cassés");
            A("filter.check", "Needs a look", "要確認", "Prüfen", "확인 필요", "需检查", "À vérifier");
            A("filter.dup", "Duplicates", "重複", "Duplikate", "중복", "重复", "Doublons");
            A("filter.moved", "Moved out (_broken-songs)", "隔離済み (_broken-songs)", "Ausgelagert (_broken-songs)", "격리됨 (_broken-songs)", "已移出 (_broken-songs)", "Mis à l'écart (_broken-songs)");

            // columns and cells
            A("col.song", "Song", "曲", "Song", "곡", "歌曲", "Morceau");
            A("col.genre", "Genre", "ジャンル", "Genre", "장르", "分类", "Genre");
            A("col.status", "Status", "状態", "Status", "상태", "状态", "État");
            A("col.dup", "Duplicate", "重複", "Duplikat", "중복", "重复", "Doublon");
            A("moved.tag", "[moved out]", "[隔離済み]", "[ausgelagert]", "[격리됨]", "[已移出]", "[à l'écart]");
            A("yes", "yes", "あり", "ja", "있음", "有", "oui");
            A("summary", "{0} songs   {1} mappable   {2} repairable   {3} broken   {4} duplicates", "{0} 曲   難易度修正可 {1}   修復可能 {2}   破損 {3}   重複 {4}", "{0} Songs   {1} mappbar   {2} reparierbar   {3} kaputt   {4} Duplikate", "{0}곡   난이도 수정 {1}   복구 가능 {2}   손상 {3}   중복 {4}", "{0} 首   可修正难度 {1}   可修复 {2}   已损坏 {3}   重复 {4}", "{0} morceaux   {1} à corriger   {2} réparables   {3} cassés   {4} doublons");

            // status
            A("st.Ok", "OK", "OK", "OK", "정상", "正常", "OK");
            A("st.Fixed", "OK again", "修復済み", "Wieder OK", "다시 정상", "已恢复", "De nouveau OK");
            A("st.Map", "Mappable", "難易度修正可", "Mappbar", "난이도 수정 가능", "可修正难度", "Diff. à corriger");
            A("st.Repair", "Repairable", "修復可能", "Reparierbar", "복구 가능", "可修复", "Réparable");
            A("st.MapRepair", "Map + repair", "難易度 + 修復", "Mappen + Rep.", "난이도 + 복구", "难度 + 修复", "Diff. + réparer");
            A("st.Broken", "Broken", "破損", "Kaputt", "손상됨", "已损坏", "Cassé");
            A("st.Check", "Needs a look", "要確認", "Prüfen", "확인 필요", "需检查", "À vérifier");

            // actions
            A("act.map", "Map", "難易度を修正", "Mappen", "난이도 수정", "修正难度", "Corriger la difficulté");
            A("act.repair", "Repair", "修復", "Reparieren", "복구", "修复", "Réparer");
            A("act.both", "Map + repair", "難易度を修正 + 修復", "Mappen + Reparieren", "난이도 수정 + 복구", "修正难度 + 修复", "Corriger + réparer");
            A("act.out", "Move out broken", "破損曲を隔離", "Kaputte auslagern", "손상된 곡 격리", "移出损坏歌曲", "Mettre à l'écart");
            A("act.back", "Back to music", "music に戻す", "Zurück in music", "music으로 되돌리기", "移回 music", "Remettre dans music");
            A("why.map", "Rewrites the difficulty in the chart header. Master becomes ULTIMA.",
                "譜面ヘッダーの難易度を書き換えます。Master は ULTIMA になります。",
                "Schreibt die Stufe im Chart-Header um. Master wird ULTIMA.",
                "채보 헤더의 난이도를 바꿉니다. Master는 ULTIMA가 됩니다.",
                "改写谱面文件头中的难度。Master 会变为 ULTIMA。",
                "Réécrit la difficulté dans l'en-tête du chart. Master devient ULTIMA.");
            A("why.repair", "Copies charts, audio and covers into the song folder, also from a duplicate of the song. Corrects audio, cover and song ID entries and moves song folders that are not inside a genre folder. The genre stays as it is.", "譜面・音源・ジャケットを曲フォルダーにコピーします (重複している同じ曲からも)。音源・ジャケット・曲 ID の指定を修正し、ジャンルフォルダー直下にない曲フォルダーを移動します。ジャンルは変わりません。", "Kopiert Charts, Audio und Cover in den Songordner, auch aus einem Duplikat des Songs. Korrigiert Einträge für Audio, Cover und Song-ID und verschiebt Songordner, die nicht direkt in einem Genre-Ordner liegen. Das Genre bleibt, wie es ist.", "채보, 음원, 커버를 곡 폴더로 복사합니다(중복된 같은 곡에서도). 음원, 커버, 곡 ID 항목을 수정하고 장르 폴더 바로 아래에 없는 곡 폴더를 옮깁니다. 장르는 그대로 유지됩니다.", "将谱面、音频和封面复制到歌曲文件夹，也会从重复的同一歌曲中复制。修正音频、封面和歌曲 ID 条目，并移动不在分类文件夹下的歌曲文件夹。分类保持不变。", "Copie les charts, l'audio et les pochettes dans le dossier du morceau, aussi depuis un doublon. Corrige les entrées audio, pochette et identifiant, et déplace les dossiers qui ne sont pas directement dans un genre. Le genre ne change pas.");
            A("why.both", "Repairs first, then rewrites the difficulties.", "先に修復し、その後で難易度を書き換えます。", "Repariert zuerst und schreibt dann die Stufen um.",
                "먼저 복구한 다음 난이도를 바꿉니다.", "先修复，再改写难度。", "Répare d'abord, puis réécrit les difficultés.");
            A("why.out", "Moves songs without audio to data\\_broken-songs.", "音源のない曲を data\\_broken-songs に移動します。", "Verschiebt Songs ohne Audio nach data\\_broken-songs.",
                "음원이 없는 곡을 data\\_broken-songs로 옮깁니다.", "将缺少音频的歌曲移动到 data\\_broken-songs。", "Déplace les morceaux sans audio vers data\\_broken-songs.");
            A("why.back", "Moves these songs from data\\_broken-songs back to where they were in data\\music. They are checked again afterwards, so anything still missing shows up in the list.", "これらの曲を data\\_broken-songs から data\\music の元の場所に戻します。その後もう一度チェックされ、まだ不足しているものはリストに表示されます。", "Verschiebt diese Songs aus data\\_broken-songs zurück an ihren alten Platz in data\\music. Danach werden sie neu geprüft, noch Fehlendes steht dann in der Liste.", "이 곡들을 data\\_broken-songs에서 data\\music의 원래 위치로 되돌립니다. 이후 다시 검사하며, 아직 누락된 내용은 목록에 표시됩니다.", "将这些歌曲从 data\\_broken-songs 移回 data\\music 中的原位置。之后会重新检查，仍缺少的内容会显示在列表中。", "Remet ces morceaux de data\\_broken-songs à leur place d'origine dans data\\music. Ils sont ensuite vérifiés à nouveau : ce qui manque encore apparaît dans la liste.");
            A("confirm", "{0}\nSongs: {1}\n\n{2}\n\n“Undo” can take all of this back. Continue?",
                "{0}\n曲数: {1}\n\n{2}\n\nすべて「元に戻す」で取り消せます。続けますか？",
                "{0}\nSongs: {1}\n\n{2}\n\nAlles lässt sich mit „Rückgängig“ zurücknehmen. Fortfahren?",
                "{0}\n곡 수: {1}\n\n{2}\n\n모두 ‘실행 취소’로 되돌릴 수 있습니다. 계속할까요?",
                "{0}\n歌曲数：{1}\n\n{2}\n\n所有更改都可用“撤销”还原。是否继续？",
                "{0}\nMorceaux : {1}\n\n{2}\n\nTout peut être défait avec « Annuler ». Continuer ?");
            A("confirm.unsure", "Careful: {0} of them may be real WORLD'S END charts.", "注意: うち {0} 曲は本物の WORLD'S END 譜面かもしれません。", "Achtung: {0} davon könnten echte WORLD'S END sein.",
                "주의: 그중 {0}곡은 실제 WORLD'S END 채보일 수 있습니다.", "注意：其中 {0} 首可能是真正的 WORLD'S END 谱面。", "Attention : {0} d'entre eux sont peut-être de vrais charts WORLD'S END.");
            A("confirm.undo", "Undo the last run from {0}?", "{0} の最後の処理を元に戻しますか？", "Letzten Lauf vom {0} zurücknehmen?", "{0}의 마지막 작업을 취소할까요?", "撤销 {0} 的上次操作？", "Annuler la dernière opération du {0} ?");

            // loader and status line
            A("load.games", "Searching for UMIGURI…", "UMIGURI を検索中…", "Suche UMIGURI…", "UMIGURI 검색 중…", "正在搜索 UMIGURI…", "Recherche d'UMIGURI…");
            A("load.songs", "Searching for songs…", "曲を検索中…", "Suche Songs…", "곡 검색 중…", "正在搜索歌曲…", "Recherche des morceaux…");
            A("load.undo", "Undoing…", "元に戻しています…", "Nehme zurück…", "되돌리는 중…", "正在撤销…", "Annulation en cours…");
            A("load.found", "UMIGURI folders found: {0}", "見つかった UMIGURI フォルダー: {0}", "Gefundene UMIGURI-Ordner: {0}", "찾은 UMIGURI 폴더: {0}", "已找到 UMIGURI 文件夹：{0}", "Dossiers UMIGURI trouvés : {0}");
            A("say.search", "Search finished. UMIGURI folders found: {0}", "検索が完了しました。見つかった UMIGURI フォルダー: {0}", "Suche fertig. Gefundene UMIGURI-Ordner: {0}", "검색 완료. 찾은 UMIGURI 폴더: {0}", "搜索完成。已找到 UMIGURI 文件夹：{0}", "Recherche terminée. Dossiers UMIGURI trouvés : {0}");
            A("say.nogame", "UMIGURI was not found. Please use “Choose folder…”.", "UMIGURI が見つかりません。「フォルダーを選択…」で指定してください。", "UMIGURI nicht gefunden. Bitte über „Ordner wählen…“ angeben.",
                "UMIGURI를 찾을 수 없습니다. ‘폴더 선택…’으로 지정하세요.", "未找到 UMIGURI。请使用“选择文件夹…”指定。", "UMIGURI est introuvable. Utilisez « Choisir un dossier… ».");
            A("say.scanned", "Scan finished. Songs found: {0}", "スキャンが完了しました。見つかった曲: {0}", "Scan fertig. Gefundene Songs: {0}", "스캔 완료. 찾은 곡: {0}", "扫描完成。已找到歌曲：{0}", "Analyse terminée. Morceaux trouvés : {0}");
            A("say.failed", "Scan failed: {0}", "スキャンに失敗しました: {0}", "Fehler beim Scan: {0}", "스캔 실패: {0}", "扫描失败：{0}", "Échec de l'analyse : {0}");
            A("say.unreadable", "{0}  Unreadable files or folders: {1}, see below.", "{0}  読み取れないファイル・フォルダー: {1} (下を参照)", "{0}  Nicht lesbare Dateien oder Ordner: {1}, siehe unten.",
                "{0}  읽을 수 없는 파일 또는 폴더: {1}, 아래 참고.", "{0}  无法读取的文件或文件夹：{1}，见下方。", "{0}  Fichiers ou dossiers illisibles : {1}, voir ci-dessous.");
            A("say.done", "{0} finished. Songs: {1}, difficulties rewritten: {2}, files copied: {3}, entries corrected: {4}, folders moved: {5}, charts converted: {7}, errors: {6}. Restart UMIGURI.", "{0} 完了。曲: {1}、難易度の書き換え: {2}、コピー: {3}、項目の修正: {4}、フォルダー移動: {5}、譜面の変換: {7}、エラー: {6}。UMIGURI を再起動してください。", "{0} fertig. Songs: {1}, Stufen umgeschrieben: {2}, Dateien kopiert: {3}, Einträge korrigiert: {4}, Ordner verschoben: {5}, Charts konvertiert: {7}, Fehler: {6}. UMIGURI neu starten.", "{0} 완료. 곡: {1}, 난이도 변경: {2}, 파일 복사: {3}, 항목 수정: {4}, 폴더 이동: {5}, 채보 변환: {7}, 오류: {6}. UMIGURI를 다시 시작하세요.", "{0} 完成。歌曲：{1}，改写难度：{2}，复制文件：{3}，修正条目：{4}，移动文件夹：{5}，转换谱面：{7}，错误：{6}。请重启 UMIGURI。", "{0} : terminé. Morceaux : {1}, difficultés réécrites : {2}, fichiers copiés : {3}, entrées corrigées : {4}, dossiers déplacés : {5}, charts convertis : {7}, erreurs : {6}. Redémarrez UMIGURI.");
            A("say.undone", "Last run undone. Errors: {0}", "最後の処理を元に戻しました。エラー: {0}", "Letzter Lauf zurückgenommen. Fehler: {0}", "마지막 작업을 취소했습니다. 오류: {0}", "已撤销上次操作。错误：{0}", "Dernière opération annulée. Erreurs : {0}");
            A("browse.hint", "Choose the UMIGURI folder or any folder inside it", "UMIGURI のフォルダー、またはその中のフォルダーを選択", "UMIGURI-Ordner oder einen Ordner darin wählen",
                "UMIGURI 폴더 또는 그 안의 폴더를 선택하세요", "选择 UMIGURI 文件夹或其中的任意文件夹", "Choisissez le dossier UMIGURI ou un dossier qu'il contient");
            A("browse.wrong", "There is no UMIGURI here. The folder must contain UMIGURI.exe and data\\music.", "ここに UMIGURI はありません。UMIGURI.exe と data\\music を含むフォルダーが必要です。",
                "Hier liegt kein UMIGURI. Der Ordner muss UMIGURI.exe und data\\music enthalten.", "여기에는 UMIGURI가 없습니다. 폴더에 UMIGURI.exe와 data\\music이 있어야 합니다.",
                "此处没有 UMIGURI。文件夹必须包含 UMIGURI.exe 和 data\\music。", "UMIGURI ne se trouve pas ici. Le dossier doit contenir UMIGURI.exe et data\\music.");
            A("errors", "Errors: {0}", "エラー: {0}", "Fehler: {0}", "오류: {0}", "错误：{0}", "Erreurs : {0}");

            // details
            A("d.hint", "Select a song to see its charts, problems and planned changes.", "曲を選ぶと、譜面・問題・予定されている変更が表示されます。", "Song anklicken, um Charts, Probleme und geplante Änderungen zu sehen.",
                "곡을 선택하면 채보, 문제, 예정된 변경 사항이 표시됩니다.", "选择歌曲以查看谱面、问题和计划的更改。", "Sélectionnez un morceau pour voir ses charts, ses problèmes et les changements prévus.");
            A("d.empty", "No songs found.", "曲が見つかりません。", "Keine Songs gefunden.", "곡을 찾을 수 없습니다.", "未找到歌曲。", "Aucun morceau trouvé.");
            A("d.unreadable", "Unreadable:", "読み取り不可:", "Nicht lesbar:", "읽을 수 없음:", "无法读取：", "Illisible :");
            A("d.level", "Level", "レベル", "Level", "레벨", "等级", "Niveau");
            A("d.problems", "Problems:", "問題:", "Probleme:", "문제:", "问题：", "Problèmes :");
            A("d.plan", "Repair would:", "修復の内容:", "Reparieren würde:", "복구 시 수행할 작업:", "修复将执行：", "La réparation va :");
            A("d.copychart", "copy {0} here: {1}", "{0} をここにコピー: {1}", "{0} hierher kopieren: {1}", "{0} 채보를 여기로 복사: {1}", "将 {0} 复制到此处：{1}", "copier {0} ici : {1}");
            A("d.copyfile", "copy file here: {0}", "ファイルをここにコピー: {0}", "Datei hierher kopieren: {0}", "파일을 여기로 복사: {0}", "将文件复制到此处：{0}", "copier le fichier ici : {0}");
            A("d.header", "set {0} in {1}: {2}", "{1} の{0}を設定: {2}", "{0} setzen in {1}: {2}", "{1}의 {0} 설정: {2}", "设置 {1} 的{0}：{2}", "définir {0} dans {1} : {2}");
            A("d.move", "move the song folder to: {0}", "曲フォルダーの移動先: {0}", "Songordner verschieben nach: {0}", "곡 폴더를 이동: {0}", "将歌曲文件夹移动到：{0}", "déplacer le dossier du morceau vers : {0}");
            A("d.dups", "Duplicates:", "重複:", "Duplikate:", "중복:", "重复：", "Doublons :");
            A("d.notes", "Notes:", "備考:", "Hinweise:", "참고:", "备注：", "Remarques :");

            // problems and notes
            A("p.nodiff", "Difficulty not recognised: {0}", "難易度を判別できません: {0}", "Stufe nicht erkennbar: {0}", "난이도를 알 수 없음: {0}", "无法识别难度：{0}", "Difficulté non reconnue : {0}");
            A("p.many", "Several different charts for {0}, please pick one yourself: {1}", "{0} に異なる譜面が複数あります。自分で選んでください: {1}", "Mehrere verschiedene Charts für {0}, bitte selbst wählen: {1}",
                "{0}에 서로 다른 채보가 여러 개 있습니다. 직접 선택하세요: {1}", "{0} 有多个不同的谱面，请自行选择：{1}", "Plusieurs charts différents pour {0}, à choisir vous-même : {1}");
            A("p.taken", "{0} is used more than once: {1}", "{0} が重複しています: {1}", "{0} ist mehrfach belegt: {1}", "{0}이(가) 중복 사용됨: {1}", "{0} 被多次占用：{1}", "{0} est utilisé plusieurs fois : {1}");
            A("p.we", "May be a real WORLD'S END chart. Check the box only if it should be Master.", "本物の WORLD'S END 譜面の可能性があります。Master にする場合だけチェックしてください。",
                "Evtl. ein echtes WORLD'S END. Nur anhaken, wenn es Master sein soll.", "실제 WORLD'S END 채보일 수 있습니다. Master로 쓸 때만 체크하세요.",
                "可能是真正的 WORLD'S END 谱面。仅当它应为 Master 时才勾选。", "Peut-être un vrai chart WORLD'S END. À cocher seulement s'il doit être Master.");
            A("p.ids", "The difficulties have different song IDs: {0}", "難易度ごとに曲 ID が異なります: {0}", "Die Stufen haben verschiedene Song-IDs: {0}", "난이도별 곡 ID가 다릅니다: {0}", "各难度的歌曲 ID 不同：{0}", "Les difficultés ont des identifiants de morceau différents : {0}");
            A("p.audio", "{0}: audio is missing ({1})", "{0}: 音源がありません ({1})", "{0}: Audio fehlt ({1})", "{0}: 음원 없음 ({1})", "{0}：缺少音频（{1}）", "{0} : audio manquant ({1})");
            A("p.otheraudio", "Other audio files present: {0}. None is a clear match.", "他の音源ファイル: {0} 個。明確に一致するものはありません。", "Andere Audiodateien vorhanden: {0}. Keine passt eindeutig.",
                "다른 음원 파일: {0}개. 확실히 일치하는 것이 없습니다.", "存在其他音频文件：{0} 个，均无法明确匹配。", "Autres fichiers audio présents : {0}. Aucun ne correspond clairement.");
            A("p.loose", "The charts lie next to other songs. Please move them into their own song folder.", "譜面が他の曲と同じ場所にあります。専用の曲フォルダーに移動してください。",
                "Charts liegen lose neben anderen Songs. Bitte in einen eigenen Songordner verschieben.", "채보가 다른 곡들과 섞여 있습니다. 별도의 곡 폴더로 옮기세요.",
                "谱面与其他歌曲混放。请移到单独的歌曲文件夹。", "Les charts se trouvent à côté d'autres morceaux. Déplacez-les dans leur propre dossier.");
            A("p.deep", "Lies too deep and contains other songs. Please sort it by hand.", "階層が深すぎ、他の曲も含まれています。手動で整理してください。", "Liegt zu tief und enthält andere Songs. Bitte von Hand sortieren.",
                "너무 깊은 위치에 있고 다른 곡도 들어 있습니다. 직접 정리하세요.", "层级过深且包含其他歌曲。请手动整理。", "Trop profond et contient d'autres morceaux. À trier à la main.");
            A("n.other", "Another version of {0} in a subfolder stays where it is: {1}", "サブフォルダーにある {0} の別バージョンはそのまま残します: {1}", "Andere Version von {0} im Unterordner, bleibt liegen: {1}",
                "하위 폴더에 있는 {0}의 다른 버전은 그대로 둡니다: {1}", "子文件夹中 {0} 的另一版本保持不动：{1}", "Une autre version de {0} dans un sous-dossier reste en place : {1}");
            A("n.cover", "Cover is missing: {0}", "ジャケットがありません: {0}", "Cover fehlt: {0}", "커버 없음: {0}", "缺少封面：{0}", "Pochette manquante : {0}");
            A("loose", "(loose files)", "(単独ファイル)", "(lose Dateien)", "(낱개 파일)", "（散落文件）", "(fichiers isolés)");

            // duplicates
            A("dup.same", "identical charts", "同一の譜面", "identische Charts", "동일한 채보", "谱面相同", "charts identiques");
            A("dup.song", "same song", "同じ曲", "gleicher Song", "같은 곡", "同一首歌", "même morceau");
            A("dup.title", "same title and artist", "曲名とアーティストが同じ", "gleicher Titel und Artist", "제목과 아티스트 동일", "标题和艺术家相同", "même titre et artiste");
            A("dup.id", "same song ID, other title", "曲 ID が同じで曲名が違う", "gleiche Song-ID, anderer Titel", "곡 ID는 같고 제목이 다름", "歌曲 ID 相同，标题不同", "même identifiant, autre titre");

            // file type and missing content
            A("col.type", "Type", "形式", "Typ", "형식", "格式", "Type");
            A("col.missing", "Missing", "不足", "Fehlt", "누락", "缺少", "Manquant");
            A("m.audio", "Audio", "音源", "Audio", "음원", "音频", "Audio");
            A("m.cover", "Cover", "ジャケット", "Cover", "커버", "封面", "Pochette");
            A("m.id", "Song ID", "曲 ID", "Song-ID", "곡 ID", "歌曲 ID", "Identifiant");
            A("m.level", "Level", "レベル", "Level", "레벨", "等级", "Niveau");
            A("m.diff", "Difficulty", "難易度", "Stufe", "난이도", "难度", "Difficulté");
            A("st.Incomplete", "Missing content", "不足あり", "Unvollständig", "누락 있음", "内容缺失", "Incomplet");
            A("filter.missing", "Missing content", "不足あり", "Unvollständig", "누락 있음", "内容缺失", "Incomplets");
            A("filter.sus", "SUS format", "SUS 形式", "SUS-Format", "SUS 형식", "SUS 格式", "Format SUS");
            A("act.convert", "Convert SUS to UGC", "SUS を UGC に変換", "SUS in UGC umwandeln", "SUS를 UGC로 변환", "SUS 转 UGC", "Convertir SUS en UGC");
            A("why.convert", "Converts all SUS charts of these songs to UGC, with the correct difficulties. A song is converted completely or not at all: if a note could get lost, its SUS files stay. The SUS originals are kept in data\\_umiguri-tools-backup.", "これらの曲の SUS 譜面をすべて、正しい難易度で UGC に変換します。曲ごとに全部変換するか、まったく変換しないかのどちらかです。ノーツが失われる可能性がある場合、SUS はそのまま残ります。元の SUS は data\\_umiguri-tools-backup に保存されます。", "Wandelt alle SUS-Charts dieser Songs in UGC um, mit den richtigen Stufen. Ein Song wird ganz oder gar nicht umgewandelt: Könnte eine Note verloren gehen, bleiben seine SUS-Dateien. Die SUS-Originale liegen danach in data\\_umiguri-tools-backup.", "이 곡들의 모든 SUS 채보를 올바른 난이도로 UGC로 변환합니다. 곡 단위로 전부 변환하거나 전혀 변환하지 않습니다. 노트가 손실될 수 있으면 SUS 파일을 그대로 둡니다. SUS 원본은 data\\_umiguri-tools-backup에 보관됩니다.", "将这些歌曲的所有 SUS 谱面转换为 UGC，并使用正确的难度。每首歌要么全部转换，要么完全不转换：若可能丢失音符，则保留其 SUS 文件。SUS 原文件保存在 data\\_umiguri-tools-backup。", "Convertit en UGC tous les charts SUS de ces morceaux, avec les bonnes difficultés. Un morceau est converti entièrement ou pas du tout : si une note risque d'être perdue, ses fichiers SUS restent. Les originaux SUS sont conservés dans data\\_umiguri-tools-backup.");
            A("c.exists", "{0} already exists", "{0} は既に存在します", "{0} existiert schon", "{0}이(가) 이미 있습니다", "{0} 已存在", "{0} existe déjà");

            // audio switch
            A("act.audio", "Switch audio", "音源を切り替え", "Audio umschalten", "음원 전환", "切换音频", "Changer l'audio");
            A("why.audio", "All charts in the folder of this song will play “{0}”. No audio file is changed or deleted. The offset stays the same, so the notes only match if both versions have the same timing.", "この曲のフォルダーにあるすべての譜面が「{0}」を再生するようになります。音源ファイルは変更も削除もされません。オフセットはそのままなので、両方の音源のタイミングが同じ場合にのみノーツが合います。", "Alle Charts im Ordner dieses Songs spielen danach „{0}“. Es wird keine Audiodatei geändert oder gelöscht. Der Versatz bleibt gleich, die Noten passen also nur, wenn beide Versionen das gleiche Timing haben.", "이 곡 폴더의 모든 채보가 '{0}'을(를) 재생하게 됩니다. 음원 파일은 변경되거나 삭제되지 않습니다. 오프셋은 그대로이므로 두 버전의 타이밍이 같을 때만 노트가 맞습니다.", "该歌曲文件夹中的所有谱面都将播放“{0}”。不会更改或删除任何音频文件。偏移保持不变，因此只有两个版本的时间轴相同时音符才会对齐。", "Tous les charts du dossier de ce morceau joueront « {0} ». Aucun fichier audio n'est modifié ni supprimé. Le décalage reste le même : les notes ne correspondent que si les deux versions ont le même timing.");

            // deleting, moved out songs, questions
            A("act.delete", "Delete", "削除", "Löschen", "삭제", "删除", "Supprimer");
            A("why.delete", "Takes these songs with all their files out of the library:\n{0}\n\nThe files stay in data\\_umiguri-tools-backup until you delete that folder yourself.", "これらの曲をすべてのファイルごとライブラリーから取り除きます:\n{0}\n\nファイルは、自分でそのフォルダーを削除するまで data\\_umiguri-tools-backup に残ります。", "Entfernt diese Songs mit allen Dateien aus der Bibliothek:\n{0}\n\nDie Dateien bleiben in data\\_umiguri-tools-backup, bis du diesen Ordner selbst löschst.", "이 곡들을 모든 파일과 함께 라이브러리에서 제거합니다:\n{0}\n\n파일은 직접 그 폴더를 삭제할 때까지 data\\_umiguri-tools-backup에 남아 있습니다.", "将这些歌曲及其所有文件从曲库中移除：\n{0}\n\n在您自行删除该文件夹之前，文件会保留在 data\\_umiguri-tools-backup。", "Retire ces morceaux et tous leurs fichiers de la bibliothèque :\n{0}\n\nLes fichiers restent dans data\\_umiguri-tools-backup tant que vous ne supprimez pas ce dossier.");
            A("more", "… and {0} more", "… 他 {0} 曲", "… und {0} weitere", "… 외 {0}곡", "… 以及另外 {0} 首", "… et {0} de plus");
            A("showmoved", "Show moved out ({0})", "隔離済みを表示 ({0})", "Ausgelagerte anzeigen ({0})", "격리된 곡 표시 ({0})", "显示已移出 ({0})", "Afficher mis à l'écart ({0})");
            A("ask.yes", "Yes", "はい", "Ja", "예", "是", "Oui");
            A("ask.no", "No", "いいえ", "Nein", "아니요", "否", "Non");

            // conversion refused
            A("c.syntax", "cannot read this line: {0}", "読み取れない行: {0}", "Zeile nicht lesbar: {0}", "읽을 수 없는 줄: {0}", "无法读取此行：{0}", "ligne illisible : {0}");
            A("c.note", "unknown note at {0} ({1})", "{0} に不明なノーツ ({1})", "unbekannte Note bei {0} ({1})", "{0}에 알 수 없는 노트 ({1})", "{0} 处有未知音符（{1}）", "note inconnue à {0} ({1})");
            A("c.overlap", "overlapping notes at {0}", "{0} でノーツが重なっています", "überlappende Noten bei {0}", "{0}에서 노트가 겹침", "{0} 处音符重叠", "notes superposées à {0}");
            A("c.open", "HOLD or SLIDE without start or end at {0}", "{0} の HOLD / SLIDE に始点または終点がありません", "HOLD oder SLIDE ohne Anfang oder Ende bei {0}", "{0}의 HOLD 또는 SLIDE에 시작이나 끝이 없음", "{0} 处的 HOLD 或 SLIDE 缺少起点或终点", "HOLD ou SLIDE sans début ou fin à {0}");
            A("c.airhold", "AIR-HOLD without a matching AIR at {0}", "{0} の AIR-HOLD に対応する AIR がありません", "AIR-HOLD ohne passendes AIR bei {0}", "{0}의 AIR-HOLD에 맞는 AIR가 없음", "{0} 处的 AIR-HOLD 没有对应的 AIR", "AIR-HOLD sans AIR correspondant à {0}");
            A("c.air", "AIR does not fit the note below it at {0}", "{0} の AIR が下のノーツと一致しません", "AIR passt nicht zur Note darunter bei {0}", "{0}의 AIR가 아래 노트와 맞지 않음", "{0} 处的 AIR 与下方音符不匹配", "AIR ne correspond pas à la note en dessous à {0}");
            A("c.meter", "unsupported time signature in bar {0} ({1})", "{0} 小節目の拍子は未対応です ({1})", "Taktart in Takt {0} nicht unterstützt ({1})", "{0}마디의 박자는 지원되지 않음 ({1})", "第 {0} 小节的拍号不受支持（{1}）", "mesure {0} : signature rythmique non prise en charge ({1})");

            // errors
            A("e.changed", "{0}: was changed since then and stays", "{0}: その後変更されたため残します", "{0}: wurde seitdem geändert und bleibt liegen", "{0}: 이후 변경되어 그대로 둡니다", "{0}：此后已被更改，予以保留", "{0} : modifié depuis, conservé");
            A("e.missing", "{0}: not found", "{0}: 見つかりません", "{0}: nicht gefunden", "{0}: 찾을 수 없음", "{0}：未找到", "{0} : introuvable");
            A("e.others", "The folder contains other songs, please move it by hand", "フォルダーに他の曲が含まれています。手動で移動してください", "Ordner enthält andere Songs, bitte von Hand verschieben",
                "폴더에 다른 곡이 들어 있습니다. 직접 옮기세요", "文件夹包含其他歌曲，请手动移动", "Le dossier contient d'autres morceaux, déplacez-le à la main");
        }
    }
}
