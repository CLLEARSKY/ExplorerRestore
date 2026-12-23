using System.Globalization;

namespace ExplorerRestore.Services;

public sealed record LanguageOption(string Code, string Name);

internal static class LocalizationService
{
    public static IReadOnlyList<LanguageOption> Languages { get; } = new[]
    {
        new LanguageOption("ru-RU", "Русский"),
        new LanguageOption("en-US", "English"),
        new LanguageOption("de-DE", "Deutsch"),
        new LanguageOption("es-ES", "Español"),
        new LanguageOption("fr-FR", "Français"),
        new LanguageOption("it-IT", "Italiano"),
        new LanguageOption("pt-PT", "Português"),
        new LanguageOption("pl-PL", "Polski"),
        new LanguageOption("tr-TR", "Türkçe"),
        new LanguageOption("zh-CN", "中文")
    };

    private static readonly Dictionary<string, string[]> Text = new()
    {
        ["subtitle"] = ["Мониторинг и восстановление окон Проводника", "Monitor and restore File Explorer windows", "Datei-Explorer-Fenster überwachen und wiederherstellen", "Supervisa y restaura ventanas del Explorador de archivos", "Surveiller et restaurer les fenêtres de l’Explorateur de fichiers", "Monitora e ripristina le finestre di Esplora file", "Monitorize e restaure janelas do Explorador de Ficheiros", "Monitoruj i przywracaj okna Eksploratora plików", "Dosya Gezgini pencerelerini izleyin ve geri yükleyin", "监视并恢复文件资源管理器窗口"],
        ["settings"] = ["Настройки", "Settings", "Einstellungen", "Configuración", "Paramètres", "Impostazioni", "Definições", "Ustawienia", "Ayarlar", "设置"],
        ["state"] = ["СОСТОЯНИЕ", "STATUS", "STATUS", "ESTADO", "ÉTAT", "STATO", "ESTADO", "STAN", "DURUM", "状态"],
        ["active"] = ["Мониторинг активен", "Monitoring is active", "Überwachung aktiv", "Supervisión activa", "Surveillance active", "Monitoraggio attivo", "Monitorização ativa", "Monitorowanie aktywne", "İzleme etkin", "监视已启用"],
        ["windows"] = ["ОКОН", "WINDOWS", "FENSTER", "VENTANAS", "FENÊTRES", "FINESTRE", "JANELAS", "OKNA", "PENCERELER", "窗口"],
        ["tabs"] = ["ВКЛАДКИ", "TABS", "TABS", "PESTAÑAS", "ONGLETS", "SCHEDE", "SEPARADORES", "KARTY", "SEKMELER", "选项卡"],
        ["last"] = ["ПОСЛЕДНЕЕ", "LAST SAVED", "ZULETZT", "ÚLTIMO", "DERNIER", "ULTIMO", "ÚLTIMO", "OSTATNI", "SON", "上次保存"],
        ["previewHint"] = ["Сохранённые окна и вкладки можно посмотреть кнопкой «Просмотреть».", "Use “Preview” to see saved windows and tabs.", "Gespeicherte Fenster und Tabs finden Sie unter „Vorschau“.", "Pulsa «Vista previa» para ver las ventanas y pestañas guardadas.", "Utilisez « Aperçu » pour voir les fenêtres et onglets enregistrés.", "Usa «Anteprima» per vedere finestre e schede salvate.", "Use «Pré-visualizar» para ver as janelas e separadores guardados.", "Kliknij „Podgląd”, aby zobaczyć zapisane okna i karty.", "Kaydedilen pencereleri ve sekmeleri görmek için “Önizleme”yi seçin.", "点击“预览”查看已保存的窗口和选项卡。"],
        ["lastSession"] = ["Последняя сессия", "Last session", "Letzte Sitzung", "Última sesión", "Dernière session", "Ultima sessione", "Última sessão", "Ostatnia sesja", "Son oturum", "上次会话"],
        ["noWindows"] = ["Нет сохранённых окон.", "No saved windows.", "Keine gespeicherten Fenster.", "No hay ventanas guardadas.", "Aucune fenêtre enregistrée.", "Nessuna finestra salvata.", "Não existem janelas guardadas.", "Brak zapisanych okien.", "Kaydedilmiş pencere yok.", "没有保存的窗口。"],
        ["preview"] = ["Просмотреть", "Preview", "Vorschau", "Vista previa", "Aperçu", "Anteprima", "Pré-visualizar", "Podgląd", "Önizleme", "预览"],
        ["save"] = ["Сохранить", "Save", "Speichern", "Guardar", "Enregistrer", "Salva", "Guardar", "Zapisz", "Kaydet", "保存"],
        ["restore"] = ["Восстановить", "Restore", "Wiederherstellen", "Restaurar", "Restaurer", "Ripristina", "Restaurar", "Przywróć", "Geri yükle", "恢复"],
        ["hide"] = ["Скрыть", "Hide", "Ausblenden", "Ocultar", "Masquer", "Nascondi", "Ocultar", "Ukryj", "Gizle", "隐藏"],
        ["close"] = ["Закрыть", "Close", "Schließen", "Cerrar", "Fermer", "Chiudi", "Fechar", "Zamknij", "Kapat", "关闭"],
        ["general"] = ["Общие", "General", "Allgemein", "General", "Général", "Generale", "Geral", "Ogólne", "Genel", "常规"],
        ["notifications"] = ["Уведомления", "Notifications", "Benachrichtigungen", "Notificaciones", "Notifications", "Notifiche", "Notificações", "Powiadomienia", "Bildirimler", "通知"],
        ["history"] = ["История", "History", "Verlauf", "Historial", "Historique", "Cronologia", "Histórico", "Historia", "Geçmiş", "历史记录"],
        ["autoSave"] = ["Автосохранение", "Auto-save", "Automatisch speichern", "Guardado automático", "Enregistrement automatique", "Salvataggio automatico", "Guardar automaticamente", "Autozapis", "Otomatik kaydetme", "自动保存"],
        ["autoRestore"] = ["Автовосстановление при запуске", "Restore on startup", "Beim Start wiederherstellen", "Restaurar al iniciar", "Restaurer au démarrage", "Ripristina all’avvio", "Restaurar ao iniciar", "Przywracaj przy uruchomieniu", "Başlangıçta geri yükle", "启动时恢复"],
        ["restoreLayout"] = ["Восстанавливать порядок вкладок и расположение окон", "Restore tab order and window positions", "Tab-Reihenfolge und Fensterpositionen wiederherstellen", "Restaurar el orden de las pestañas y la posición de las ventanas", "Restaurer l’ordre des onglets et la position des fenêtres", "Ripristina l’ordine delle schede e la posizione delle finestre", "Restaurar a ordem dos separadores e a posição das janelas", "Przywracaj kolejność kart i położenie okien", "Sekme sırasını ve pencere konumlarını geri yükle", "恢复选项卡顺序和窗口位置"],
        ["startWindows"] = ["Запуск с Windows", "Start with Windows", "Mit Windows starten", "Iniciar con Windows", "Démarrer avec Windows", "Avvia con Windows", "Iniciar com o Windows", "Uruchamiaj z systemem Windows", "Windows ile başlat", "随 Windows 启动"],
        ["hotkeys"] = ["Горячие клавиши", "Keyboard shortcuts", "Tastenkombinationen", "Atajos de teclado", "Raccourcis clavier", "Scorciatoie da tastiera", "Atalhos de teclado", "Skróty klawiszowe", "Klavye kısayolları", "键盘快捷键"],
        ["disabled"] = ["Отключены", "Disabled", "Deaktiviert", "Desactivados", "Désactivés", "Disattivate", "Desativados", "Wyłączone", "Devre dışı", "已禁用"],
        ["hotkeyNames"] = ["Ctrl+Shift+S и Ctrl+Shift+R", "Ctrl+Shift+S and Ctrl+Shift+R", "Strg+Umschalt+S und Strg+Umschalt+R", "Ctrl+Mayús+S y Ctrl+Mayús+R", "Ctrl+Maj+S et Ctrl+Maj+R", "Ctrl+Maiusc+S e Ctrl+Maiusc+R", "Ctrl+Shift+S e Ctrl+Shift+R", "Ctrl+Shift+S i Ctrl+Shift+R", "Ctrl+Shift+S ve Ctrl+Shift+R", "Ctrl+Shift+S 和 Ctrl+Shift+R"],
        ["saveInterval"] = ["Интервал автосохранения, минут", "Auto-save interval, minutes", "Intervall für automatisches Speichern (Minuten)", "Intervalo de guardado automático (minutos)", "Intervalle d’enregistrement automatique (minutes)", "Intervallo di salvataggio automatico (minuti)", "Intervalo de gravação automática (minutos)", "Interwał autozapisu (minuty)", "Otomatik kaydetme aralığı (dakika)", "自动保存间隔（分钟）"],
        ["historyCount"] = ["Количество сохранений в истории", "Number of history entries", "Anzahl der Verlaufseinträge", "Número de elementos del historial", "Nombre d’entrées dans l’historique", "Numero di elementi nella cronologia", "Número de itens no histórico", "Liczba wpisów historii", "Geçmiş kaydı sayısı", "历史记录数量"],
        ["excluded"] = ["Исключённые папки", "Excluded folders", "Ausgeschlossene Ordner", "Carpetas excluidas", "Dossiers exclus", "Cartelle escluse", "Pastas excluídas", "Wykluczone foldery", "Hariç tutulan klasörler", "排除的文件夹"],
        ["onePathPerLine"] = ["Один полный путь на строку", "One full path per line", "Ein vollständiger Pfad pro Zeile", "Una ruta completa por línea", "Un chemin complet par ligne", "Un percorso completo per riga", "Um caminho completo por linha", "Pełna ścieżka w każdym wierszu", "Her satıra bir tam yol", "每行填写一个完整路径"],
        ["saveSettings"] = ["Сохранить настройки", "Save settings", "Einstellungen speichern", "Guardar configuración", "Enregistrer les paramètres", "Salva impostazioni", "Guardar definições", "Zapisz ustawienia", "Ayarları kaydet", "保存设置"],
        ["trayNotifications"] = ["Уведомления в трее", "Tray notifications", "Infobereich-Benachrichtigungen", "Notificaciones en la bandeja", "Notifications dans la zone de notification", "Notifiche nell’area di notifica", "Notificações na área de notificação", "Powiadomienia w zasobniku", "Bildirim alanı bildirimleri", "通知区域提醒"],
        ["notificationsDescription"] = ["Сообщения появляются при сохранении и восстановлении состояния.", "Notifications appear when saving or restoring a session.", "Beim Speichern und Wiederherstellen einer Sitzung werden Benachrichtigungen angezeigt.", "Se muestran avisos al guardar o restaurar una sesión.", "Des notifications s’affichent lors de l’enregistrement ou de la restauration d’une session.", "Vengono mostrate notifiche quando si salva o ripristina una sessione.", "São apresentadas notificações ao guardar ou restaurar uma sessão.", "Powiadomienia są wyświetlane podczas zapisywania i przywracania sesji.", "Oturum kaydedilirken veya geri yüklenirken bildirim gösterilir.", "保存或恢复会话时显示通知。"],
        ["historyDescription"] = ["Выберите сохранение для просмотра или восстановления.", "Select a saved session to view or restore.", "Wählen Sie eine Sitzung zum Anzeigen oder Wiederherstellen aus.", "Selecciona una sesión para verla o restaurarla.", "Sélectionnez une session à afficher ou à restaurer.", "Seleziona una sessione da visualizzare o ripristinare.", "Selecione uma sessão para ver ou restaurar.", "Wybierz zapisaną sesję do wyświetlenia lub przywrócenia.", "Görüntülemek veya geri yüklemek için bir oturum seçin.", "选择要查看或恢复的会话。"],
        ["historyTitle"] = ["История сохранений", "Saved sessions", "Gespeicherte Sitzungen", "Sesiones guardadas", "Sessions enregistrées", "Sessioni salvate", "Sessões guardadas", "Zapisane sesje", "Kaydedilen oturumlar", "已保存的会话"],
        ["historySearchPlaceholder"] = ["Поиск по папкам или дате", "Search folders or date", "Ordner oder Datum suchen", "Buscar carpetas o fecha", "Rechercher un dossier ou une date", "Cerca cartelle o data", "Pesquisar pastas ou data", "Szukaj folderów lub daty", "Klasörlerde veya tarihte ara", "搜索文件夹或日期"],
        ["historySearchCount"] = ["Показано сохранений: {0} из {1}", "Sessions shown: {0} of {1}", "Angezeigte Sitzungen: {0} von {1}", "Sesiones mostradas: {0} de {1}", "Sessions affichées : {0} sur {1}", "Sessioni visualizzate: {0} di {1}", "Sessões apresentadas: {0} de {1}", "Wyświetlone sesje: {0} z {1}", "Gösterilen oturumlar: {0} / {1}", "显示会话：{0} / {1}"],
        ["savedStatus"] = ["Состояние сохранено", "State saved", "Status gespeichert", "Estado guardado", "État enregistré", "Stato salvato", "Estado guardado", "Stan zapisany", "Durum kaydedildi", "状态已保存"],
        ["windowLine"] = ["Окно {0}: {1}", "Window {0}: {1}", "Fenster {0}: {1}", "Ventana {0}: {1}", "Fenêtre {0} : {1}", "Finestra {0}: {1}", "Janela {0}: {1}", "Okno {0}: {1}", "Pencere {0}: {1}", "窗口 {0}：{1}"],
        ["noHistory"] = ["Сохранений пока нет.", "No saved sessions yet.", "Noch keine Sitzungen gespeichert.", "Aún no hay sesiones guardadas.", "Aucune session enregistrée.", "Nessuna sessione salvata.", "Ainda não existem sessões guardadas.", "Brak zapisanych sesji.", "Henüz kaydedilmiş oturum yok.", "尚无已保存的会话。"],
        ["historyNoMatches"] = ["По запросу ничего не найдено.", "No sessions match your search.", "Keine Sitzungen gefunden.", "No se encontraron sesiones.", "Aucune session trouvée.", "Nessuna sessione trovata.", "Não foram encontradas sessões.", "Nie znaleziono sesji.", "Aramayla eşleşen oturum yok.", "未找到匹配的会话。"],
        ["deleteHistoryTitle"] = ["Удалить сохранение?", "Delete saved session?", "Gespeicherte Sitzung löschen?", "¿Eliminar sesión guardada?", "Supprimer la session enregistrée ?", "Eliminare la sessione salvata?", "Eliminar sessão guardada?", "Usunąć zapisaną sesję?", "Kaydedilen oturum silinsin mi?", "删除已保存的会话？"],
        ["deleteHistoryBody"] = ["Это сохранение будет удалено без возможности восстановления.", "This saved session will be permanently deleted.", "Diese gespeicherte Sitzung wird dauerhaft gelöscht.", "Esta sesión guardada se eliminará permanentemente.", "Cette session sera supprimée définitivement.", "Questa sessione verrà eliminata definitivamente.", "Esta sessão será eliminada permanentemente.", "Ta sesja zostanie trwale usunięta.", "Bu kayıtlı oturum kalıcı olarak silinecek.", "此保存的会话将被永久删除。"],
        ["moreFolders"] = ["… и другие папки", "… and more folders", "… und weitere Ordner", "… y más carpetas", "… et d’autres dossiers", "… e altre cartelle", "… e mais pastas", "… i więcej folderów", "… ve diğer klasörler", "……以及其他文件夹"],
        ["restoreThis"] = ["Восстановить это", "Restore this", "Diese Sitzung wiederherstellen", "Restaurar esta", "Restaurer", "Ripristina", "Restaurar esta", "Przywróć", "Bunu geri yükle", "恢复此会话"],
        ["autoRestored"] = ["Восстановлено элементов: {0}", "Restored items: {0}", "Wiederhergestellte Elemente: {0}", "Elementos restaurados: {0}", "Éléments restaurés : {0}", "Elementi ripristinati: {0}", "Itens restaurados: {0}", "Przywrócone elementy: {0}", "Geri yüklenen öğe: {0}", "已恢复项目：{0}"],
        ["language"] = ["Язык интерфейса", "Display language", "Anzeigesprache", "Idioma de la interfaz", "Langue de l’interface", "Lingua dell’interfaccia", "Idioma da interface", "Język interfejsu", "Arayüz dili", "显示语言"],
        ["saveNow"] = ["Сохранить сейчас", "Save now", "Jetzt speichern", "Guardar ahora", "Enregistrer maintenant", "Salva ora", "Guardar agora", "Zapisz teraz", "Şimdi kaydet", "立即保存"],
        ["showWindow"] = ["Показать окно", "Show window", "Fenster anzeigen", "Mostrar ventana", "Afficher la fenêtre", "Mostra finestra", "Mostrar janela", "Pokaż okno", "Pencereyi göster", "显示窗口"],
        ["exit"] = ["Выход", "Exit", "Beenden", "Salir", "Quitter", "Esci", "Sair", "Zakończ", "Çıkış", "退出"],
        ["saved"] = ["Сохранено {0} вкладок", "Saved {0} tabs", "{0} Tabs gespeichert", "Se han guardado {0} pestañas", "{0} onglets enregistrés", "Salvate {0} schede", "{0} separadores guardados", "Zapisano kart: {0}", "{0} sekme kaydedildi", "已保存 {0} 个选项卡"],
        ["autoSaved"] = ["Автосохранено: {0} вкладок", "Auto-saved: {0} tabs", "Automatisch gespeichert: {0} Tabs", "Guardado automático: {0} pestañas", "Enregistrement automatique : {0} onglets", "Salvataggio automatico: {0} schede", "Guardado automático: {0} separadores", "Autozapisano kart: {0}", "Otomatik kaydedildi: {0} sekme", "已自动保存 {0} 个选项卡"],
        ["restoreComplete"] = ["Восстановление завершено", "Restore complete", "Wiederherstellung abgeschlossen", "Restauración completada", "Restauration terminée", "Ripristino completato", "Restauro concluído", "Przywracanie zakończone", "Geri yükleme tamamlandı", "恢复完成"],
        ["settingsSaved"] = ["Настройки сохранены", "Settings saved", "Einstellungen gespeichert", "Configuración guardada", "Paramètres enregistrés", "Impostazioni salvate", "Definições guardadas", "Ustawienia zapisane", "Ayarlar kaydedildi", "设置已保存"],
        ["historySaved"] = ["Сохранение восстановлено", "Saved session restored", "Gespeicherte Sitzung wiederhergestellt", "Sesión guardada restaurada", "Session enregistrée restaurée", "Sessione salvata ripristinata", "Sessão guardada restaurada", "Przywrócono zapisaną sesję", "Kaydedilen oturum geri yüklendi", "已恢复保存的会话"],
        ["previewTitle"] = ["Сохранённые папки и вкладки", "Saved folders and tabs", "Gespeicherte Ordner und Tabs", "Carpetas y pestañas guardadas", "Dossiers et onglets enregistrés", "Cartelle e schede salvate", "Pastas e separadores guardados", "Zapisane foldery i karty", "Kaydedilen klasörler ve sekmeler", "已保存的文件夹和选项卡"],
        ["noSavedFolders"] = ["Сохранённых папок нет.", "No saved folders.", "Keine gespeicherten Ordner.", "No hay carpetas guardadas.", "Aucun dossier enregistré.", "Nessuna cartella salvata.", "Não existem pastas guardadas.", "Brak zapisanych folderów.", "Kaydedilmiş klasör yok.", "没有已保存的文件夹。"],
        ["savedAt"] = ["Сохранено: {0}", "Saved: {0}", "Gespeichert: {0}", "Guardado: {0}", "Enregistré : {0}", "Salvato: {0}", "Guardado: {0}", "Zapisano: {0}", "Kaydedildi: {0}", "保存时间：{0}"],
        ["windowTabs"] = ["Окно {0} — вкладок: {1}", "Window {0} — tabs: {1}", "Fenster {0} — Tabs: {1}", "Ventana {0} — pestañas: {1}", "Fenêtre {0} — onglets : {1}", "Finestra {0} — schede: {1}", "Janela {0} — separadores: {1}", "Okno {0} — karty: {1}", "Pencere {0} — sekme: {1}", "窗口 {0} — 选项卡：{1}"],
        ["willCreate"] = ["будет создана", "will be created", "wird erstellt", "se creará", "sera créé", "verrà creata", "será criada", "zostanie utworzony", "oluşturulacak", "将创建"],
        ["alreadyOpen"] = ["уже открыта", "already open", "bereits geöffnet", "ya está abierta", "déjà ouvert", "già aperta", "já aberta", "jest już otwarty", "zaten açık", "已打开"],
        ["willRestore"] = ["будет восстановлена", "will be restored", "wird wiederhergestellt", "se restaurará", "sera restauré", "verrà ripristinata", "será restaurada", "zostanie przywrócony", "geri yüklenecek", "将恢复"],
        ["restoreConfirmTitle"] = ["Восстановить сохранённую структуру?", "Restore saved layout?", "Gespeicherte Struktur wiederherstellen?", "¿Restaurar la estructura guardada?", "Restaurer la structure enregistrée ?", "Ripristinare la struttura salvata?", "Restaurar a estrutura guardada?", "Przywrócić zapisaną strukturę?", "Kaydedilen düzen geri yüklensin mi?", "恢复已保存的布局？"],
        ["restoreConfirmBody"] = ["Лишние окна и вкладки Проводника будут закрыты, а сохранённые группы восстановлены. Файлы и папки на диске не удаляются.", "Extra File Explorer windows and tabs will be closed, and the saved groups restored. Files and folders on disk will not be deleted.", "Zusätzliche Explorer-Fenster und Tabs werden geschlossen und die gespeicherten Gruppen wiederhergestellt. Dateien und Ordner auf dem Laufwerk werden nicht gelöscht.", "Se cerrarán las ventanas y pestañas adicionales del Explorador y se restaurarán los grupos guardados. No se eliminarán archivos ni carpetas del disco.", "Les fenêtres et onglets supplémentaires de l’Explorateur seront fermés et les groupes enregistrés restaurés. Aucun fichier ni dossier ne sera supprimé du disque.", "Le finestre e le schede aggiuntive di Esplora file verranno chiuse e i gruppi salvati ripristinati. I file e le cartelle sul disco non verranno eliminati.", "As janelas e separadores extra do Explorador serão fechados e os grupos guardados restaurados. Os ficheiros e pastas no disco não serão eliminados.", "Dodatkowe okna i karty Eksploratora zostaną zamknięte, a zapisane grupy przywrócone. Pliki i foldery na dysku nie zostaną usunięte.", "Ek Dosya Gezgini pencereleri ve sekmeleri kapatılır, kaydedilen gruplar geri yüklenir. Diskteki dosyalar ve klasörler silinmez.", "额外的文件资源管理器窗口和选项卡将关闭，并恢复已保存的分组。不会删除磁盘上的文件或文件夹。"],
        ["cancel"] = ["Отмена", "Cancel", "Abbrechen", "Cancelar", "Annuler", "Annulla", "Cancelar", "Anuluj", "İptal", "取消"],
        ["historyRestoreError"] = ["Не удалось восстановить историю", "Could not restore session", "Sitzung konnte nicht wiederhergestellt werden", "No se pudo restaurar la sesión", "Impossible de restaurer la session", "Impossibile ripristinare la sessione", "Não foi possível restaurar a sessão", "Nie udało się przywrócić sesji", "Oturum geri yüklenemedi", "无法恢复会话"],
        ["delete"] = ["Удалить", "Delete", "Löschen", "Eliminar", "Supprimer", "Elimina", "Eliminar", "Usuń", "Sil", "删除"],
        ["exportSession"] = ["Экспорт сессии", "Export session", "Sitzung exportieren", "Exportar sesión", "Exporter la session", "Esporta sessione", "Exportar sessão", "Eksportuj sesję", "Oturumu dışa aktar", "导出会话"],
        ["importSession"] = ["Импорт сессии", "Import session", "Sitzung importieren", "Importar sesión", "Importer la session", "Importa sessione", "Importar sessão", "Importuj sesję", "Oturumu içe aktar", "导入会话"],
        ["noSessionToExport"] = ["Нет сохранённой сессии для экспорта.", "There is no saved session to export.", "Es gibt keine gespeicherte Sitzung zum Exportieren.", "No hay ninguna sesión guardada para exportar.", "Aucune session enregistrée à exporter.", "Nessuna sessione salvata da esportare.", "Não existe uma sessão guardada para exportar.", "Brak zapisanej sesji do wyeksportowania.", "Dışa aktarılacak kayıtlı oturum yok.", "没有可导出的已保存会话。"],
        ["sessionExported"] = ["Сессия экспортирована", "Session exported", "Sitzung exportiert", "Sesión exportada", "Session exportée", "Sessione esportata", "Sessão exportada", "Wyeksportowano sesję", "Oturum dışa aktarıldı", "会话已导出"],
        ["sessionImported"] = ["Сессия импортирована", "Session imported", "Sitzung importiert", "Sesión importada", "Session importée", "Sessione importata", "Sessão importada", "Zaimportowano sesję", "Oturum içe aktarıldı", "会话已导入"],
        ["exportSessionError"] = ["Не удалось экспортировать сессию", "Could not export session", "Sitzung konnte nicht exportiert werden", "No se pudo exportar la sesión", "Impossible d’exporter la session", "Impossibile esportare la sessione", "Não foi possível exportar a sessão", "Nie udało się wyeksportować sesji", "Oturum dışa aktarılamadı", "无法导出会话"],
        ["importSessionError"] = ["Не удалось импортировать сессию", "Could not import session", "Sitzung konnte nicht importiert werden", "No se pudo importar la sesión", "Impossible d’importer la session", "Impossibile importare la sessione", "Não foi possível importar a sessão", "Nie udało się zaimportować sesji", "Oturum içe aktarılamadı", "无法导入会话"],
        ["jsonFileType"] = ["JSON", "JSON", "JSON", "JSON", "JSON", "JSON", "JSON", "JSON", "JSON", "JSON"],
        ["pin"] = ["Закрепить", "Pin", "Anheften", "Fijar", "Épingler", "Fissa", "Fixar", "Przypnij", "Sabitle", "固定"],
        ["unpin"] = ["Открепить", "Unpin", "Lösen", "Dejar de fijar", "Désépingler", "Rimuovi", "Desafixar", "Odepnij", "Sabitlemeyi kaldır", "取消固定"],
        ["pinned"] = ["Закреплено", "Pinned", "Angeheftet", "Fijado", "Épinglé", "Fissato", "Fixado", "Przypięte", "Sabitlendi", "已固定"],
        ["rename"] = ["Переименовать", "Rename", "Umbenennen", "Cambiar nombre", "Renommer", "Rinomina", "Mudar o nome", "Zmień nazwę", "Yeniden adlandır", "重命名"],
        ["renameTitle"] = ["Переименовать сохранение", "Rename saved session", "Gespeicherte Sitzung umbenennen", "Cambiar el nombre de la sesión", "Renommer la session enregistrée", "Rinomina sessione salvata", "Mudar o nome da sessão guardada", "Zmień nazwę zapisanej sesji", "Kaydedilen oturumu yeniden adlandır", "重命名已保存的会话"],
        ["renamePlaceholder"] = ["Название сохранения", "Session name", "Sitzungsname", "Nombre de la sesión", "Nom de la session", "Nome della sessione", "Nome da sessão", "Nazwa sesji", "Oturum adı", "会话名称"]
    };

    private static int _languageIndex;

    public static string CurrentCode { get; private set; } = "ru-RU";

    public static void SetLanguage(string? code)
    {
        var selectedCode = code;
        if (string.IsNullOrWhiteSpace(selectedCode))
        {
            var systemLanguage = CultureInfo.CurrentUICulture.Name;
            selectedCode = Languages.FirstOrDefault(language =>
                language.Code.Equals(systemLanguage, StringComparison.OrdinalIgnoreCase) ||
                language.Code.StartsWith(systemLanguage.Split('-')[0] + "-", StringComparison.OrdinalIgnoreCase))?.Code ?? "ru-RU";
        }

        _languageIndex = Array.FindIndex(Languages.ToArray(), language =>
            language.Code.Equals(selectedCode, StringComparison.OrdinalIgnoreCase));
        if (_languageIndex < 0)
        {
            _languageIndex = 0;
            selectedCode = Languages[0].Code;
        }

        CurrentCode = selectedCode!;
    }

    public static string Get(string key) =>
        Text.TryGetValue(key, out var translations) ? translations[_languageIndex] : key;

    public static string Format(string key, params object[] arguments) =>
        string.Format(CultureInfo.GetCultureInfo(CurrentCode), Get(key), arguments);
}
