import type { AppLanguage } from '../types/streamvault';

export interface LocalizationStrings {
  Nav_Dashboard: string;
  Nav_NewDownload: string;
  Nav_Queue: string;
  Nav_History: string;
  Nav_Library: string;
  Nav_Settings: string;
  Nav_About: string;
  Dashboard_Subtitle: string;
  Dashboard_RecentDownloads: string;
  Metric_TotalVideos: string;
  Metric_TotalPlaylists: string;
  Metric_StorageUsed: string;
  Metric_ActiveDownloads: string;
  Metric_Completed: string;
  Action_NewDownload: string;
  Action_Analyze: string;
  Action_Cancel: string;
  Action_AddToQueue: string;
  Action_SaveSettings: string;
  NewDownload_Prompt: string;
  NewDownload_Options: string;
  Queue_Subtitle: string;
  Empty_RecentDownloadsTitle: string;
  Empty_RecentDownloadsDesc: string;
  Empty_QueueTitle: string;
  Empty_QueueDesc: string;
  Empty_HistoryTitle: string;
  Empty_HistoryDesc: string;
  Empty_LibraryTitle: string;
  Empty_LibraryDesc: string;
  Settings_General: string;
  Settings_Downloads: string;
  Settings_Appearance: string;
  Settings_Advanced: string;
  Global_Idle: string;
  Global_Active: string;
}

export const LOCALIZATIONS: Record<AppLanguage, LocalizationStrings> = {
  English: {
    Nav_Dashboard: 'Dashboard',
    Nav_NewDownload: 'New Download',
    Nav_Queue: 'Download Queue',
    Nav_History: 'Download History',
    Nav_Library: 'Library',
    Nav_Settings: 'Settings',
    Nav_About: 'About',
    Dashboard_Subtitle: 'Overview of your media downloads, queue activity, and storage usage',
    Dashboard_RecentDownloads: 'Recent Downloads',
    Metric_TotalVideos: 'Videos Downloaded',
    Metric_TotalPlaylists: 'Playlists Downloaded',
    Metric_StorageUsed: 'Storage Used',
    Metric_ActiveDownloads: 'Active Downloads',
    Metric_Completed: 'Completed',
    Action_NewDownload: 'New Download',
    Action_Analyze: 'Analyze',
    Action_Cancel: 'Cancel',
    Action_AddToQueue: 'Add to Queue',
    Action_SaveSettings: 'Save Settings',
    NewDownload_Prompt: 'Enter YouTube Video, Playlist, or Channel URL',
    NewDownload_Options: 'Download Options',
    Queue_Subtitle: 'Manage active, queued, paused, and completed downloads',
    Empty_RecentDownloadsTitle: 'No downloads yet',
    Empty_RecentDownloadsDesc: 'Start a new download to track your videos, playlists, and storage here.',
    Empty_QueueTitle: 'Download queue is empty',
    Empty_QueueDesc: 'Analyze a video, playlist, or channel in New Download to queue tasks.',
    Empty_HistoryTitle: 'No download history',
    Empty_HistoryDesc: 'Completed, failed, and cancelled downloads will appear here.',
    Empty_LibraryTitle: 'Your local library is empty',
    Empty_LibraryDesc: 'Downloaded media files in your output directory will be organized here.',
    Settings_General: 'General',
    Settings_Downloads: 'Downloads',
    Settings_Appearance: 'Appearance',
    Settings_Advanced: 'Advanced',
    Global_Idle: 'Queue Idle',
    Global_Active: 'active',
  },
  French: {
    Nav_Dashboard: 'Tableau de bord',
    Nav_NewDownload: 'Nouveau téléchargement',
    Nav_Queue: "File d'attente",
    Nav_History: 'Historique',
    Nav_Library: 'Bibliothèque',
    Nav_Settings: 'Paramètres',
    Nav_About: 'À propos',
    Dashboard_Subtitle: "Aperçu de vos téléchargements, de la file d'attente et du stockage",
    Dashboard_RecentDownloads: 'Téléchargements récents',
    Metric_TotalVideos: 'Vidéos téléchargées',
    Metric_TotalPlaylists: 'Listes de lecture',
    Metric_StorageUsed: 'Espace utilisé',
    Metric_ActiveDownloads: 'Téléchargements actifs',
    Metric_Completed: 'Terminés',
    Action_NewDownload: 'Nouveau téléchargement',
    Action_Analyze: 'Analyser',
    Action_Cancel: 'Annuler',
    Action_AddToQueue: 'Ajouter à la file',
    Action_SaveSettings: 'Enregistrer',
    NewDownload_Prompt: 'Entrez une URL de vidéo, playlist ou chaîne YouTube',
    NewDownload_Options: 'Options de téléchargement',
    Queue_Subtitle: 'Gérez les téléchargements actifs, en pause et terminés',
    Empty_RecentDownloadsTitle: 'Aucun téléchargement',
    Empty_RecentDownloadsDesc: 'Lancez un téléchargement pour suivre vos fichiers et votre espace disque ici.',
    Empty_QueueTitle: "La file d'attente est vide",
    Empty_QueueDesc: 'Analysez une vidéo, une playlist ou une chaîne pour ajouter des tâches.',
    Empty_HistoryTitle: 'Aucun historique',
    Empty_HistoryDesc: 'Les téléchargements terminés, échoués ou annulés apparaîtront ici.',
    Empty_LibraryTitle: 'Votre bibliothèque locale est vide',
    Empty_LibraryDesc: 'Les fichiers multimédias enregistrés seront organisés ici.',
    Settings_General: 'Général',
    Settings_Downloads: 'Téléchargements',
    Settings_Appearance: 'Apparence',
    Settings_Advanced: 'Avancé',
    Global_Idle: 'File inactive',
    Global_Active: 'actif(s)',
  },
  Arabic: {
    Nav_Dashboard: 'لوحة التحكم',
    Nav_NewDownload: 'تنزيل جديد',
    Nav_Queue: 'قائمة الانتظار',
    Nav_History: 'السجل',
    Nav_Library: 'المكتبة',
    Nav_Settings: 'الإعدادات',
    Nav_About: 'حول التطبيق',
    Dashboard_Subtitle: 'نظرة عامة على التنزيلات والنشاط ومساحة التخزين المستخدمة',
    Dashboard_RecentDownloads: 'أحدث التنزيلات',
    Metric_TotalVideos: 'الفيديوهات المنزلة',
    Metric_TotalPlaylists: 'قوائم التشغيل',
    Metric_StorageUsed: 'المساحة المستخدمة',
    Metric_ActiveDownloads: 'التنزيلات النشطة',
    Metric_Completed: 'المكتملة',
    Action_NewDownload: 'تنزيل جديد',
    Action_Analyze: 'تحليل',
    Action_Cancel: 'إلغاء',
    Action_AddToQueue: 'إضافة إلى القائمة',
    Action_SaveSettings: 'حفظ الإعدادات',
    NewDownload_Prompt: 'أدخل رابط فيديو أو قائمة تشغيل أو قناة يوتيوب',
    NewDownload_Options: 'خيارات التنزيل',
    Queue_Subtitle: 'إدارة التنزيلات النشطة والمتوقفة مؤقتاً والمكتملة',
    Empty_RecentDownloadsTitle: 'لا توجد تنزيلات بعد',
    Empty_RecentDownloadsDesc: 'ابدأ تنزيلاً جديداً لمتابعة ملفاتك ومساحة التخزين هنا.',
    Empty_QueueTitle: 'قائمة الانتظار فارغة',
    Empty_QueueDesc: 'قم بتحليل رابط فيديو أو قائمة تشغيل لإضافة مهام جديدة.',
    Empty_HistoryTitle: 'لا يوجد سجل تنزيلات',
    Empty_HistoryDesc: 'ستظهر هنا التنزيلات المكتملة والفاشلة والملغاة.',
    Empty_LibraryTitle: 'المكتبة المحلية فارغة',
    Empty_LibraryDesc: 'سيتم تنظيم ملفات الوسائط المنزلة هنا تلقائياً.',
    Settings_General: 'عام',
    Settings_Downloads: 'التنزيلات',
    Settings_Appearance: 'المظهر',
    Settings_Advanced: 'متقدم',
    Global_Idle: 'القائمة خاملة',
    Global_Active: 'نشط',
  },
};
