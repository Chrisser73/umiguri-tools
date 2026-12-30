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
        public static readonly string[] Names = { "English", "日本語", "Deutsch", "한국어", "简体中文", "Français" };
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
            A("filter.map", "Mappable", "変換可能", "Mappbar", "변환 가능", "可转换", "Convertibles");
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
            A("summary", "{0} songs   {1} mappable   {2} repairable   {3} broken   {4} duplicates",
                "{0} 曲   変換可能 {1}   修復可能 {2}   破損 {3}   重複 {4}",
                "{0} Songs   {1} mappbar   {2} reparierbar   {3} kaputt   {4} Duplikate",
                "{0}곡   변환 가능 {1}   복구 가능 {2}   손상 {3}   중복 {4}",
                "{0} 首   可转换 {1}   可修复 {2}   已损坏 {3}   重复 {4}",
                "{0} morceaux   {1} convertibles   {2} réparables   {3} cassés   {4} doublons");

            // status
            A("st.Ok", "OK", "OK", "OK", "정상", "正常", "OK");
            A("st.Fixed", "OK again", "修復済み", "Wieder OK", "다시 정상", "已恢复", "De nouveau OK");
            A("st.Map", "Mappable", "変換可能", "Mappbar", "변환 가능", "可转换", "Convertible");
            A("st.Repair", "Repairable", "修復可能", "Reparierbar", "복구 가능", "可修复", "Réparable");
            A("st.MapRepair", "Map + repair", "変換 + 修復", "Mappen + Rep.", "변환 + 복구", "转换 + 修复", "Conv. + réparer");
            A("st.Broken", "Broken", "破損", "Kaputt", "손상됨", "已损坏", "Cassé");
            A("st.Check", "Needs a look", "要確認", "Prüfen", "확인 필요", "需检查", "À vérifier");

            // actions
            A("act.map", "Map", "変換", "Mappen", "변환", "转换", "Convertir");
            A("act.repair", "Repair", "修復", "Reparieren", "복구", "修复", "Réparer");
            A("act.both", "Map + repair", "変換 + 修復", "Mappen + Reparieren", "변환 + 복구", "转换 + 修复", "Convertir + réparer");
            A("act.out", "Move out broken", "破損曲を隔離", "Kaputte auslagern", "손상된 곡 격리", "移出损坏歌曲", "Mettre à l'écart");
            A("act.back", "Back to music", "music に戻す", "Zurück in music", "music으로 되돌리기", "移回 music", "Remettre dans music");
            A("why.map", "Rewrites the difficulty in the chart header. Master becomes ULTIMA.",
                "譜面ヘッダーの難易度を書き換えます。Master は ULTIMA になります。",
                "Schreibt die Stufe im Chart-Header um. Master wird ULTIMA.",
                "채보 헤더의 난이도를 바꿉니다. Master는 ULTIMA가 됩니다.",
                "改写谱面文件头中的难度。Master 会变为 ULTIMA。",
                "Réécrit la difficulté dans l'en-tête du chart. Master devient ULTIMA.");
            A("why.repair", "Copies charts, audio and covers into the song folder, corrects audio entries and moves misplaced song folders.",
                "譜面・音源・ジャケットを曲フォルダーにコピーし、音源の指定を修正し、場所が違う曲フォルダーを移動します。",
                "Kopiert Charts, Audio und Cover in den Songordner, korrigiert Audio-Einträge und verschiebt falsch liegende Songordner.",
                "채보, 음원, 커버를 곡 폴더로 복사하고 음원 항목을 수정하며 위치가 잘못된 곡 폴더를 옮깁니다.",
                "将谱面、音频和封面复制到歌曲文件夹，修正音频条目，并移动位置错误的歌曲文件夹。",
                "Copie les charts, l'audio et les pochettes dans le dossier du morceau, corrige les entrées audio et déplace les dossiers mal placés.");
            A("why.both", "Repairs first, then rewrites the difficulties.", "先に修復し、その後で難易度を書き換えます。", "Repariert zuerst und schreibt dann die Stufen um.",
                "먼저 복구한 다음 난이도를 바꿉니다.", "先修复，再改写难度。", "Répare d'abord, puis réécrit les difficultés.");
            A("why.out", "Moves songs without audio to data\\_broken-songs.", "音源のない曲を data\\_broken-songs に移動します。", "Verschiebt Songs ohne Audio nach data\\_broken-songs.",
                "음원이 없는 곡을 data\\_broken-songs로 옮깁니다.", "将缺少音频的歌曲移动到 data\\_broken-songs。", "Déplace les morceaux sans audio vers data\\_broken-songs.");
            A("why.back", "Moves songs that have audio again from data\\_broken-songs back to data\\music.",
                "音源が揃った曲を data\\_broken-songs から data\\music に戻します。",
                "Verschiebt Songs, die wieder Audio haben, aus data\\_broken-songs zurück nach data\\music.",
                "음원이 다시 갖춰진 곡을 data\\_broken-songs에서 data\\music으로 되돌립니다.",
                "将已补全音频的歌曲从 data\\_broken-songs 移回 data\\music。",
                "Remet dans data\\music les morceaux de data\\_broken-songs qui ont de nouveau leur audio.");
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
            A("load.games", "Searching for games…", "ゲームを検索中…", "Suche nach Spielen…", "게임 검색 중…", "正在搜索游戏…", "Recherche de jeux…");
            A("load.songs", "Scanning songs…", "曲をスキャン中…", "Scanne Songs…", "곡 스캔 중…", "正在扫描歌曲…", "Analyse des morceaux…");
            A("load.undo", "Undoing…", "元に戻しています…", "Nehme zurück…", "되돌리는 중…", "正在撤销…", "Annulation en cours…");
            A("load.found", "Games found: {0}", "見つかったゲーム: {0}", "Gefundene Spiele: {0}", "찾은 게임: {0}", "已找到游戏：{0}", "Jeux trouvés : {0}");
            A("say.search", "Search finished. Games in the list: {0}", "検索が完了しました。リスト内のゲーム: {0}", "Suche fertig. Spiele in der Liste: {0}", "검색 완료. 목록의 게임: {0}", "搜索完成。列表中的游戏：{0}", "Recherche terminée. Jeux dans la liste : {0}");
            A("say.nogame", "UMIGURI was not found. Please use “Choose folder…”.", "UMIGURI が見つかりません。「フォルダーを選択…」で指定してください。", "UMIGURI nicht gefunden. Bitte über „Ordner wählen…“ angeben.",
                "UMIGURI를 찾을 수 없습니다. ‘폴더 선택…’으로 지정하세요.", "未找到 UMIGURI。请使用“选择文件夹…”指定。", "UMIGURI est introuvable. Utilisez « Choisir un dossier… ».");
            A("say.scanned", "Scan finished.", "スキャンが完了しました。", "Scan fertig.", "스캔 완료.", "扫描完成。", "Analyse terminée.");
            A("say.failed", "Scan failed: {0}", "スキャンに失敗しました: {0}", "Fehler beim Scan: {0}", "스캔 실패: {0}", "扫描失败：{0}", "Échec de l'analyse : {0}");
            A("say.unreadable", "{0}  Unreadable files or folders: {1}, see below.", "{0}  読み取れないファイル・フォルダー: {1} (下を参照)", "{0}  Nicht lesbare Dateien oder Ordner: {1}, siehe unten.",
                "{0}  읽을 수 없는 파일 또는 폴더: {1}, 아래 참고.", "{0}  无法读取的文件或文件夹：{1}，见下方。", "{0}  Fichiers ou dossiers illisibles : {1}, voir ci-dessous.");
            A("say.done", "{0} finished. Songs: {1}, difficulties rewritten: {2}, files copied: {3}, audio entries corrected: {4}, folders moved: {5}, errors: {6}. Restart UMIGURI.",
                "{0} 完了。曲: {1}、難易度の書き換え: {2}、コピー: {3}、音源の修正: {4}、フォルダー移動: {5}、エラー: {6}。UMIGURI を再起動してください。",
                "{0} fertig. Songs: {1}, Stufen umgeschrieben: {2}, Dateien kopiert: {3}, Audio-Einträge korrigiert: {4}, Ordner verschoben: {5}, Fehler: {6}. UMIGURI neu starten.",
                "{0} 완료. 곡: {1}, 난이도 변경: {2}, 파일 복사: {3}, 음원 항목 수정: {4}, 폴더 이동: {5}, 오류: {6}. UMIGURI를 다시 시작하세요.",
                "{0} 完成。歌曲：{1}，改写难度：{2}，复制文件：{3}，修正音频条目：{4}，移动文件夹：{5}，错误：{6}。请重启 UMIGURI。",
                "{0} : terminé. Morceaux : {1}, difficultés réécrites : {2}, fichiers copiés : {3}, entrées audio corrigées : {4}, dossiers déplacés : {5}, erreurs : {6}. Redémarrez UMIGURI.");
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
            A("d.audio", "set audio entry: {0} → {1}", "音源の指定を変更: {0} → {1}", "Audio-Eintrag setzen: {0} → {1}", "음원 항목 설정: {0} → {1}", "设置音频条目：{0} → {1}", "définir l'entrée audio : {0} → {1}");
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

            // errors
            A("e.changed", "{0}: was changed since then and stays", "{0}: その後変更されたため残します", "{0}: wurde seitdem geändert und bleibt liegen", "{0}: 이후 변경되어 그대로 둡니다", "{0}：此后已被更改，予以保留", "{0} : modifié depuis, conservé");
            A("e.missing", "{0}: not found", "{0}: 見つかりません", "{0}: nicht gefunden", "{0}: 찾을 수 없음", "{0}：未找到", "{0} : introuvable");
            A("e.others", "The folder contains other songs, please move it by hand", "フォルダーに他の曲が含まれています。手動で移動してください", "Ordner enthält andere Songs, bitte von Hand verschieben",
                "폴더에 다른 곡이 들어 있습니다. 직접 옮기세요", "文件夹包含其他歌曲，请手动移动", "Le dossier contient d'autres morceaux, déplacez-le à la main");
        }
    }
}
