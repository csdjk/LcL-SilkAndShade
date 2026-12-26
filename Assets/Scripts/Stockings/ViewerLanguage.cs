using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class ViewerLanguage
{
    const string Preference = "SilkAndShade.Language";
    internal static readonly string[] Codes = { "zh-Hans", "zh-Hant", "en", "ja", "ko", "fr", "de", "es", "pt", "ru" };
    internal static readonly string[] Names = { "简体中文", "繁體中文", "English", "日本語", "한국어", "Français", "Deutsch", "Español", "Português", "Русский" };
    internal int Index { get; private set; }

    internal bool ShowRomanName => Codes[Index] == "zh-Hans" || Codes[Index] == "zh-Hant" ||
                                   Codes[Index] == "ja" || Codes[Index] == "ko" || Codes[Index] == "ru";

    internal ViewerLanguage()
    {
        Index = Array.IndexOf(Codes, PlayerPrefs.GetString(Preference));
        if (Index < 0)
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified: Index = 0; break;
                case SystemLanguage.ChineseTraditional: Index = 1; break;
                case SystemLanguage.Japanese: Index = 3; break;
                case SystemLanguage.Korean: Index = 4; break;
                case SystemLanguage.French: Index = 5; break;
                case SystemLanguage.German: Index = 6; break;
                case SystemLanguage.Spanish: Index = 7; break;
                case SystemLanguage.Portuguese: Index = 8; break;
                case SystemLanguage.Russian: Index = 9; break;
                default: Index = 2; break;
            }
        }
    }

    internal void Choose(int index)
    {
        PlayerPrefs.SetString(Preference, Codes[index]);
        PlayerPrefs.Save();
        Index = index;
    }

    // Keep the original catalog and object names intact. Only translate displayed text.
    internal string Text(string source)
    {
        return Index != 0 && Rows.TryGetValue(source, out var row) ? row[Index - 1] : source;
    }

    internal bool HasTranslation(string source) => Rows.ContainsKey(source);

#if UNITY_WEBGL && !UNITY_EDITOR
    [Serializable] class WebCopy { public string[] keys, values; }

    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void LcLViewerLanguage(string code, string copy);

    internal void SyncWeb()
    {
        var keys = new List<string>(Rows.Keys).ToArray();
        LcLViewerLanguage(Codes[Index], JsonUtility.ToJson(new WebCopy {
            keys = keys, values = Array.ConvertAll(keys, Text)
        }));
    }
#endif

    // 简体中文 → 繁體中文, English, 日本語, 한국어, Français, Deutsch, Español, Português, Русский
    static readonly Dictionary<string, string[]> Rows = new Dictionary<string, string[]>
    {
        { "原神", new[] { "原神", "Genshin", "原神", "원신", "Genshin", "Genshin", "Genshin", "Genshin", "Genshin" } },
        { "鸣潮", new[] { "鳴潮", "WuWa", "鳴潮", "명조", "WuWa", "WuWa", "WuWa", "WuWa", "WuWa" } },
        { "芙露德莉斯", new[] { "芙露德莉斯", "Fleurdelys", "フルールドリス", "플뢰르 드 리스", "Fleurdelys", "Fleurdelys", "Fleurdelys", "Fleurdelys", "Флёрделис" } },
        { "卡提希娅", new[] { "卡提希婭", "Cartethyia", "カルテジア", "카르티시아", "Cartethyia", "Cartethyia", "Cartethyia", "Cartethyia", "Картетия" } },
        { "光脚", new[] { "光腳", "Barefoot", "素足", "맨발", "Pieds nus", "Barfuß", "Descalza", "Descalça", "Босиком" } },
        { "脱鞋", new[] { "脫鞋", "Take off shoes", "靴を脱ぐ", "신발 벗기", "Retirer les chaussures", "Schuhe ausziehen", "Quitarse los zapatos", "Tirar os sapatos", "Снять обувь" } },
        { "穿鞋", new[] { "穿鞋", "Put on shoes", "靴を履く", "신발 신기", "Mettre les chaussures", "Schuhe anziehen", "Ponerse los zapatos", "Calçar os sapatos", "Надеть обувь" } },
        { "光照强度", new[] { "光照強度", "Intensity", "光の強さ", "광도", "Intensité", "Intensität", "Intensidad", "Intensidade", "Сила света" } },
        { "亮度", new[] { "亮度", "Brightness", "明るさ", "밝기", "Luminosité", "Helligkeit", "Brillo", "Brilho", "Яркость" } },
        { "场  景", new[] { "場  景", "Scene", "背景", "배경", "Scène", "Szene", "Escena", "Cena", "Сцена" } },
        { "场景", new[] { "場景", "Scene", "背景", "배경", "Scène", "Szene", "Escena", "Cena", "Сцена" } },
        { "星海", new[] { "星海", "Starry Sea", "星の海", "별바다", "Nuit étoilée", "Sternennacht", "Mar estelar", "Mar estelar", "Ночное небо" } },
        { "极光", new[] { "極光", "Aurora", "オーロラ", "오로라", "Aurore", "Polarlicht", "Aurora", "Aurora", "Сияние" } },
        { "晚霞", new[] { "晚霞", "Sunset", "夕焼け", "노을", "Couchant", "Abendrot", "Ocaso", "Pôr do sol", "Закат" } },
        { "薄雾", new[] { "薄霧", "Mist", "薄霧", "안개", "Brume", "Nebel", "Bruma", "Névoa", "Дымка" } },
        { "星云", new[] { "星雲", "Nebula", "星雲", "성운", "Nébuleuse", "Nebel", "Nebulosa", "Nebulosa", "Туманность" } },
        { "星光", new[] { "星光", "Starlight", "星明かり", "별빛", "Étoiles", "Sternlicht", "Estrellas", "Estrelas", "Звёзды" } },
        { "倒影", new[] { "倒影", "Reflection", "反射", "반사", "Reflet", "Spiegelung", "Reflejo", "Reflexo", "Отражение" } },
        { "加载失败，请重试", new[] { "載入失敗，請重試", "Load failed. Try again.", "読み込めません。再試行してください", "로드 실패. 다시 시도하세요", "Échec du chargement. Réessayez.", "Laden fehlgeschlagen. Erneut versuchen.", "Error al cargar. Inténtalo de nuevo.", "Erro ao carregar. Tente de novo.", "Ошибка загрузки. Повторите попытку." } },
        { "语言", new[] { "語言", "Language", "言語", "언어", "Langue", "Sprache", "Idioma", "Idioma", "Язык" } },
        { "拖动旋转     /     滚轮缩放", new[] { "拖曳旋轉     /     滾輪縮放", "Drag to rotate   /   Scroll to zoom", "ドラッグで回転   /   ホイールでズーム", "드래그로 회전   /   휠로 확대·축소", "Glisser pour tourner   /   Molette pour zoomer", "Ziehen zum Drehen   /   Scrollen zum Zoomen", "Arrastra para girar   /   Rueda para ampliar", "Arraste para girar   /   Role para ampliar", "Тяните для поворота   /   Колесо для зума" } },
        { "刻晴", new[] { "刻晴", "Keqing", "刻晴", "각청", "Keqing", "Keqing", "Keching", "Keqing", "Кэ Цин" } },
        { "黄泉", new[] { "黃泉", "Acheron", "黄泉", "아케론", "Achéron", "Acheron", "Acheron", "Acheron", "Ахерон" } },
        { "镜流", new[] { "鏡流", "Jingliu", "鏡流", "경류", "Jingliu", "Jingliu", "Jingliu", "Jingliu", "Цзинлю" } },
        { "八重神子", new[] { "八重神子", "Yae Miko", "八重神子", "야에 미코", "Yae Miko", "Yae Miko", "Yae Miko", "Yae Miko", "Яэ Мико" } },
        { "雷电将军", new[] { "雷電將軍", "Raiden Shogun", "雷電将軍", "라이덴 쇼군", "Shogun Raiden", "Shougun Raiden", "Shogun Raiden", "Shogun Raiden", "Сёгун Райдэн" } },
        { "芙宁娜", new[] { "芙寧娜", "Furina", "フリーナ", "푸리나", "Furina", "Furina", "Furina", "Furina", "Фурина" } },
        { "加载角色…", new[] { "載入角色中…", "Loading…", "読み込み中…", "불러오는 중…", "Chargement…", "Laden…", "Cargando…", "Carregando…", "Загрузка…" } },
        { "丝  袜", new[] { "絲  襪", "Hosiery", "ストッキング", "스타킹", "Bas", "Strümpfe", "Medias", "Meias", "Чулки" } },
        { "内  装", new[] { "內  著", "Lingerie", "インナー", "속옷", "Lingerie", "Wäsche", "Lencería", "Lingerie", "Бельё" } },
        { "光  照", new[] { "光  照", "Lighting", "照明", "조명", "Lumière", "Licht", "Luz", "Luz", "Свет" } },
        { "环  境", new[] { "環  境", "Ambient", "環境", "환경", "Ambiance", "Umfeld", "Ambiente", "Ambiente", "Среда" } },
        { "蓝装", new[] { "藍裝", "Blue", "青", "파랑", "Bleu", "Blau", "Azul", "Azul", "Синий" } },
        { "白装", new[] { "白裝", "White", "白", "하양", "Blanc", "Weiß", "Blanco", "Branco", "Белый" } },
        { "短发", new[] { "短髮", "Short", "ショート", "단발", "Courts", "Kurz", "Corto", "Curto", "Корот." } },
        { "长发", new[] { "長髮", "Long", "ロング", "장발", "Longs", "Lang", "Largo", "Longo", "Длин." } },
        { "雨 滴", new[] { "雨 滴", "Rain", "雨", "빗방울", "Pluie", "Regen", "Lluvia", "Chuva", "Дождь" } },
        { "雨滴设置", new[] { "雨滴設定", "Rain settings", "雨の設定", "빗방울 설정", "Réglages de la pluie", "Regen einstellen", "Ajustes de lluvia", "Ajustes da chuva", "Настройки дождя" } },
        { "雨滴密度", new[] { "雨滴密度", "Density", "雨の密度", "밀도", "Densité", "Dichte", "Densidad", "Densidade", "Густота" } },
        { "雨滴大小", new[] { "雨滴大小", "Drop size", "雨粒の大きさ", "크기", "Gouttes", "Größe", "Tamaño", "Tamanho", "Размер" } },
        { "流动速度", new[] { "流動速度", "Flow speed", "流れる速さ", "흐르는 속도", "Vitesse", "Tempo", "Velocidad", "Velocidade", "Скорость" } },
        { "水痕长度", new[] { "水痕長度", "Trail length", "水跡の長さ", "물자국 길이", "Traînées", "Spurlänge", "Estela", "Rastro", "След" } },
        { "湿润程度", new[] { "濕潤程度", "Wetness", "濡れ具合", "젖은 정도", "Humidité", "Nässe", "Humedad", "Umidade", "Влага" } },
        { "高光强度", new[] { "反光強度", "Highlights", "反射の強さ", "하이라이트", "Reflets", "Glanz", "Brillo", "Reflexos", "Блики" } },
        { "恢复默认", new[] { "還原預設值", "Reset to defaults", "初期設定に戻す", "기본값 복원", "Réinitialiser", "Zurücksetzen", "Restablecer", "Restaurar padrões", "Сбросить настройки" } },
        { "关闭", new[] { "關閉", "Close", "閉じる", "닫기", "Fermer", "Schließen", "Cerrar", "Fechar", "Закрыть" } },
        { "光照", new[] { "光照", "Lighting", "照明", "조명", "Éclairage", "Beleuchtung", "Iluminación", "Iluminação", "Освещение" } },
        { "时间", new[] { "時間", "Time", "時刻", "시간", "Heure", "Uhrzeit", "Hora", "Hora", "Время" } },
        { "光线方向", new[] { "光線方向", "Light angle", "光の向き", "빛 방향", "Angle", "Lichtrichtung", "Ángulo de luz", "Ângulo da luz", "Угол света" } },
        { "倒影模糊", new[] { "倒影模糊", "Reflection blur", "反射のぼかし", "반사 흐림", "Flou du reflet", "Unschärfe", "Reflejo difuso", "Desfoque", "Размытие" } },
        { "锁定光线", new[] { "鎖定光線", "Lock light", "光の向きを固定", "빛 방향 고정", "Verrouiller la lumière", "Lichtrichtung fixieren", "Fijar dirección de luz", "Fixar direção da luz", "Закрепить свет" } },
        { "锁定", new[] { "鎖定", "Lock", "固定", "고정", "Verrou", "Fixieren", "Fijar", "Fixar", "Фиксация" } },
        { "开", new[] { "開", "On", "オン", "켜짐", "Activé", "An", "Sí", "Sim", "Вкл." } },
        { "关", new[] { "關", "Off", "オフ", "꺼짐", "Désactivé", "Aus", "No", "Não", "Выкл." } },
        { "泛光", new[] { "泛光", "Bloom", "ブルーム", "블룸", "Halo", "Bloom", "Resplandor", "Brilho", "Свечение" } },
        { "描边", new[] { "描邊", "Outline", "輪郭線", "윤곽선", "Contour", "Kontur", "Contorno", "Contorno", "Контур" } },
        { "边缘光", new[] { "邊緣光", "Rim light", "リムライト", "림 라이트", "Liseré", "Randlicht", "Contraluz", "Luz de borda", "Ободок" } },
        { "素色", new[] { "素色", "Solid", "無地", "단색", "Uni", "Einfarbig", "Liso", "Liso", "Без узора" } },
        { "蕾丝", new[] { "蕾絲", "Lace", "レース", "레이스", "Dentelle", "Spitze", "Encaje", "Renda", "Кружево" } },
        { "缎纹", new[] { "緞紋", "Satin", "サテン", "새틴", "Satin", "Satin", "Satén", "Cetim", "Атлас" } },
        { "菱格", new[] { "菱格", "Diamonds", "ひし形", "마름모", "Losanges", "Rauten", "Rombos", "Losangos", "Ромбы" } },
        { "紫罗兰", new[] { "紫羅蘭", "Violet", "バイオレット", "보라", "Violet", "Violett", "Violeta", "Violeta", "Фиолетовый" } },
        { "黑色", new[] { "黑色", "Black", "ブラック", "검정", "Noir", "Schwarz", "Negro", "Preto", "Чёрный" } },
        { "象牙白", new[] { "象牙白", "Ivory", "アイボリー", "아이보리", "Ivoire", "Elfenbein", "Marfil", "Marfim", "Слоновая кость" } },
        { "玫瑰粉", new[] { "玫瑰粉", "Rose pink", "ローズピンク", "로즈 핑크", "Rose", "Rosa", "Rosa", "Rosa", "Розовый" } },
        { "酒红", new[] { "酒紅", "Burgundy", "ワインレッド", "버건디", "Bordeaux", "Weinrot", "Burdeos", "Vinho", "Бордовый" } },
        { "藏蓝", new[] { "藏藍", "Navy", "ネイビー", "남색", "Bleu marine", "Marineblau", "Azul marino", "Azul-marinho", "Тёмно-синий" } },
        { "浅紫", new[] { "淺紫", "Lilac", "ライラック", "연보라", "Lilas", "Flieder", "Lila", "Lilás", "Сиреневый" } },
        { "薄荷绿", new[] { "薄荷綠", "Mint", "ミントグリーン", "민트", "Vert menthe", "Mintgrün", "Verde menta", "Verde-menta", "Мятный" } },
        { "内装", new[] { "內著", "Lingerie", "インナー", "속옷", "Lingerie", "Unterwäsche", "Lencería", "Lingerie", "Бельё" } },
        { "选色", new[] { "選色", "Color", "カラー", "색상", "Couleur", "Farbe", "Color", "Cor", "Цвет" } },
        { "环境", new[] { "環境", "Ambience", "環境", "환경", "Ambiance", "Umgebung", "Ambiente", "Ambiente", "Окружение" } },
        { "背景音乐", new[] { "背景音樂", "Music", "BGM", "배경 음악", "Musique", "Musik", "Música", "Música", "Музыка" } },
        { "织物音效", new[] { "布料音效", "Fabric sounds", "衣擦れの音", "옷감 소리", "Froissement", "Stoffklang", "Sonido de tela", "Som do tecido", "Шорох ткани" } },
        { "微风", new[] { "微風", "Breeze", "そよ風", "산들바람", "Brise", "Brise", "Brisa", "Brisa", "Ветер" } },
        { "关闭{0}", new[] { "關閉{0}", "Turn off {0}", "{0}をオフにする", "{0} 끄기", "{0} · désactiver", "{0} ausschalten", "{0} · Desactivar", "{0} · Desativar", "{0} · Выключить" } },
        { "恢复{0}", new[] { "恢復{0}", "Restore {0}", "{0}を元に戻す", "{0} 복원", "{0} · rétablir", "{0} wiederherstellen", "{0} · Restaurar", "{0} · Restaurar", "{0} · Восстановить" } },
        { "丝袜", new[] { "絲襪", "Hosiery", "ストッキング", "스타킹", "Bas", "Strümpfe", "Medias", "Meias", "Чулки" } },
        { "全部", new[] { "全部", "All", "すべて", "전체", "Tous", "Alle", "Todas", "Todas", "Все" } },
        { "过膝", new[] { "過膝", "Thigh-highs", "ニーハイ", "니삭스", "Bas hauts", "Overknees", "Altas", "Longas", "Высокие" } },
        { "光泽", new[] { "光澤", "Gloss", "光沢", "광택", "Éclat", "Glanz", "Brillo", "Brilho", "Блеск" } },
        { "撤销  Ctrl+z", new[] { "復原  Ctrl+Z", "Undo  Ctrl+Z", "元に戻す  Ctrl+Z", "실행 취소  Ctrl+Z", "Annuler  Ctrl+Z", "Rückgängig  Strg+Z", "Deshacer  Ctrl+Z", "Desfazer  Ctrl+Z", "Отменить  Ctrl+Z" } },
        { "修复丝袜", new[] { "修復絲襪", "Repair stockings", "ストッキングを修復", "스타킹 복구", "Réparer les bas", "Strümpfe reparieren", "Reparar medias", "Reparar meias", "Починить чулки" } },
        { "全部解锁", new[] { "全部解除固定", "Unpin all", "固定をすべて解除", "모든 고정 해제", "Tout détacher", "Alle Nadeln lösen", "Soltar todo", "Soltar tudo", "Открепить всё" } },
        { "按 F 固定裙摆", new[] { "按 F 固定裙襬", "Press F to pin the skirt", "F でスカートの裾を固定", "F 키로 치맛자락 고정", "F pour épingler la jupe", "F drücken, um den Rock zu fixieren", "Pulsa F para fijar la falda", "Pressione F para prender a saia", "Нажмите F, чтобы закрепить юбку" } },
        { "请先解开一个固定点", new[] { "請先解除一個固定點", "Release a pin first", "先に固定を一つ解除してください", "먼저 고정을 하나 해제하세요", "Retirez d’abord une épingle", "Zuerst eine Nadel lösen", "Quita primero un alfiler", "Solte um alfinete primeiro", "Сначала снимите одну булавку" } },
        { "解开固定点", new[] { "解除固定點", "Remove pin", "固定を解除", "고정 해제", "Retirer l’épingle", "Nadel lösen", "Quitar alfiler", "Soltar alfinete", "Снять булавку" } },
        { "切换到浮空", new[] { "切換到浮空", "Hover", "浮遊する", "위로 오르기", "Léviter", "Schweben", "Flotar", "Flutuar", "Парить" } },
        { "切换到坐姿", new[] { "切換到坐姿", "Sit in midair", "空中で坐る", "다리 포개기", "S’asseoir en l’air", "Schwebend sitzen", "Sentarse en el aire", "Sentar no ar", "Сесть в воздухе" } },
        { "切换到站立", new[] { "切換到站立", "Stand", "立ち姿に戻す", "기본 자세", "Se tenir debout", "Hinstellen", "Ponerse de pie", "Ficar de pé", "Встать" } },
        { "播放待机", new[] { "播放待機動作", "Play idle animation", "待機モーションを再生", "대기 동작 재생", "Lancer l’animation au repos", "Leerlaufanimation abspielen", "Reproducir animación de reposo", "Reproduzir animação de repouso", "Запустить анимацию покоя" } },
        { "暂停待机", new[] { "暫停待機動作", "Pause idle animation", "待機モーションを一時停止", "대기 동작 일시 정지", "Suspendre l’animation au repos", "Leerlaufanimation pausieren", "Pausar animación de reposo", "Pausar animação de repouso", "Приостановить анимацию покоя" } },
        { "恢复动作", new[] { "恢復動作", "Resume animation", "モーションを再開", "동작 재개", "Reprendre l’animation", "Animation fortsetzen", "Reanudar animación", "Retomar animação", "Продолжить анимацию" } },
        { "关闭动作  T Pose", new[] { "關閉動作  T Pose", "Switch to T-pose", "T ポーズに切り替え", "T 포즈로 전환", "Passer en pose T", "Zur T-Pose wechseln", "Cambiar a pose en T", "Usar pose em T", "Принять Т-позу" } },
        { "归位", new[] { "重設視角", "Reset view", "視点をリセット", "시점 초기화", "Réinitialiser la vue", "Ansicht zurücksetzen", "Restablecer vista", "Redefinir visão", "Сбросить ракурс" } },
        { "截图  P", new[] { "截圖  P", "Screenshot  P", "スクリーンショット  P", "스크린샷  P", "Capture d’écran  P", "Screenshot  P", "Captura de pantalla  P", "Captura de tela  P", "Снимок экрана  P" } },
        { "显示界面  H", new[] { "顯示介面  H", "Show UI  H", "UI を表示  H", "UI 표시  H", "Afficher l’interface  H", "Oberfläche einblenden  H", "Mostrar interfaz  H", "Mostrar interface  H", "Показать интерфейс  H" } },
        { "隐藏界面  H", new[] { "隱藏介面  H", "Hide UI  H", "UI を隠す  H", "UI 숨기기  H", "Masquer l’interface  H", "Oberfläche ausblenden  H", "Ocultar interfaz  H", "Ocultar interface  H", "Скрыть интерфейс  H" } },
        { "已发起下载", new[] { "已開始下載", "Download started", "ダウンロード開始", "다운로드 시작", "Téléchargement lancé", "Download gestartet", "Descarga iniciada", "Download iniciado", "Загрузка началась" } },
        { "截图失败", new[] { "截圖失敗", "Screenshot failed", "撮影に失敗しました", "스크린샷 실패", "Échec de la capture", "Aufnahme fehlgeschlagen", "Error de captura", "Falha na captura", "Ошибка снимка" } },
        { "截图已保存", new[] { "截圖已儲存", "Screenshot saved", "画像を保存しました", "스크린샷 저장 완료", "Capture enregistrée", "Bild gespeichert", "Captura guardada", "Captura salva", "Снимок сохранён" } },
        { "星月原款", new[] { "星月原款", "Moon & Stars", "星と月", "별과 달", "Clair de lune", "Mondlicht", "Luz de luna", "Lua e estrelas", "Лунный свет" } },
        { "极薄黑丝", new[] { "極薄黑絲", "Sheer Black", "極薄ブラック", "시어 블랙", "Noir voile", "Hauchzart", "Negro fino", "Preto fino", "Чёрная вуаль" } },
        { "经典黑丝", new[] { "經典黑絲", "Classic Black", "定番ブラック", "클래식 블랙", "Noir classique", "Klassisch", "Negro clásico", "Preto clássico", "Классика" } },
        { "亮面黑丝", new[] { "亮面黑絲", "Glossy Black", "光沢ブラック", "글로시 블랙", "Noir brillant", "Schwarzglanz", "Negro satén", "Preto cetim", "Глянец" } },
        { "珍珠白丝", new[] { "珍珠白絲", "Pearl White", "パールホワイト", "펄 화이트", "Blanc nacré", "Perlweiß", "Blanco perla", "Branco pérola", "Жемчуг" } },
        { "自然肤色", new[] { "自然膚色", "Natural", "ナチュラル", "내추럴", "Naturel", "Naturton", "Natural", "Natural", "Телесный" } },
        { "烟灰渐变", new[] { "煙灰漸層", "Smoky Fade", "煙色グラデ", "스모키 그라데이션", "Gris fumé", "Rauchgrau", "Gris humo", "Cinza fumê", "Дымка" } },
        { "紫晶丝缎", new[] { "紫晶絲緞", "Violet Satin", "紫のサテン", "보랏빛 새틴", "Satin violet", "Violetter Satin", "Satén violeta", "Cetim violeta", "Аметист" } },
        { "花卉蕾丝", new[] { "花卉蕾絲", "Floral Lace", "花柄レース", "플로럴 레이스", "Fleurs", "Blütenspitze", "Encaje floral", "Renda floral", "Цветы" } },
        { "菱格提花", new[] { "菱格提花", "Jacquard", "菱柄織り", "자카드", "Jacquard", "Jacquard", "Jacquard", "Jacquard", "Жаккард" } },
        { "细网丝袜", new[] { "細網絲襪", "Fine Mesh", "細かい網目", "미세 망사", "Résille fine", "Feines Netz", "Malla fina", "Tela fina", "Сетка" } },
        { "蕾丝过膝袜", new[] { "蕾絲過膝襪", "Lace Tops", "レースニーハイ", "레이스 니삭스", "Haut dentelle", "Spitzenbund", "Con encaje", "Com renda", "Кружево" } },
        { "曜黑过膝", new[] { "曜黑過膝", "Onyx", "漆黒ニーハイ", "오닉스 니삭스", "Onyx", "Onyx", "Ónix", "Ônix", "Оникс" } },
        { "雪绒双线", new[] { "雪絨雙線", "Snow Stripes", "雪色の二本線", "스노 스트라이프", "Neige rayée", "Schneeweiß", "Rayas blancas", "Listras", "Белые линии" } },
        { "紫晶渐变", new[] { "紫晶漸層", "Violet Fade", "紫のグラデ", "보라 그라데이션", "Dégradé lilas", "Violettverlauf", "Degradé lila", "Lilás degradê", "Переливы" } },
        { "菱纹过膝", new[] { "菱紋過膝", "Argyle", "菱柄ニーハイ", "아가일 니삭스", "Losanges", "Rautenmuster", "Rombos", "Losangos", "Ромбы" } },
        { "星点薄纱", new[] { "星點薄紗", "Starry Veil", "星屑のヴェール", "별빛 베일", "Voile étoilé", "Sternennetz", "Velo estelar", "Véu estelar", "Звёзды" } },
        { "操作指南", new[] { "操作指南", "Controls", "操作ガイド", "조작 가이드", "Commandes", "Steuerung", "Controles", "Controles", "Управление" } },
        { "问题反馈", new[] { "意見回饋", "Feedback", "フィードバック", "의견 보내기", "Commentaires", "Feedback", "Comentarios", "Comentários", "Обратная связь" } },
        { "赞助作者", new[] { "贊助作者", "Support the creator", "作者を支援", "제작자 후원", "Soutenir l’auteur", "Autor unterstützen", "Apoyar al creador", "Apoiar o criador", "Поддержать автора" } },
        { "请使用微信扫一扫", new[] { "請使用微信掃描", "Scan with WeChat", "WeChat でスキャン", "WeChat으로 스캔하세요", "Scanner avec WeChat", "Mit WeChat scannen", "Escanea con WeChat", "Escaneie com o WeChat", "Отсканируйте в WeChat" } },
        { "作者与帮助", new[] { "作者與說明", "Creator and help", "作者とヘルプ", "제작자 및 도움말", "Auteur et aide", "Autor und Hilfe", "Autor y ayuda", "Autor e ajuda", "Автор и помощь" } },
        { "进入全屏", new[] { "進入全螢幕", "Enter fullscreen", "全画面表示", "전체 화면", "Plein écran", "Vollbild", "Pantalla completa", "Tela cheia", "Во весь экран" } },
        { "退出全屏", new[] { "結束全螢幕", "Exit fullscreen", "全画面を終了", "전체 화면 종료", "Quitter le plein écran", "Vollbild verlassen", "Salir de pantalla completa", "Sair da tela cheia", "Выйти из полноэкранного режима" } },
        { "当前浏览器不支持全屏。", new[] { "此瀏覽器不支援全螢幕。", "Fullscreen is unavailable in this browser.", "このブラウザでは全画面表示ができません。", "이 브라우저는 전체 화면을 지원하지 않습니다.", "Ce navigateur ne prend pas en charge le plein écran.", "Dieser Browser unterstützt kein Vollbild.", "Este navegador no admite la pantalla completa.", "Este navegador não oferece suporte à tela cheia.", "Браузер не поддерживает полноэкранный режим." } },
        { "观察角色", new[] { "觀察角色", "Camera", "カメラ", "카메라", "Caméra", "Kamera", "Cámara", "Câmera", "Камера" } },
        { "拖动发梢或衣摆，松手后自然回弹。轻点水面激起涟漪。", new[] { "拖曳髮梢或衣襬，放手後自然回彈。輕點水面激起漣漪。", "Drag the ends of the hair or the hem and release to let them spring back. Tap the water to make ripples.", "毛先や裾をドラッグして離すと、自然に元に戻ります。水面をタップすると波紋が広がります。", "머리카락 끝이나 옷자락을 끌다 놓으면 자연스럽게 돌아옵니다. 수면을 누르면 물결이 일어요.", "Tirez sur les pointes des cheveux ou le bas du vêtement, puis relâchez. Touchez l’eau pour créer des ondes.", "Ziehe an Haarspitzen oder Saum und lass sie zurückschwingen. Tippe aufs Wasser, um Wellen zu erzeugen.", "Arrastra las puntas del pelo o el dobladillo y suelta para que vuelvan a su sitio. Toca el agua para crear ondas.", "Arraste as pontas do cabelo ou a barra da roupa e solte. Toque na água para criar ondas.", "Потяните за кончики волос или подол и отпустите. Коснитесь воды, чтобы по ней разошлись круги." } },
        { "取下脚环", new[] { "取下腳環", "Remove anklet", "アンクレットを取る", "발목 장식 해제", "Retirer le bracelet de cheville", "Fußkettchen ablegen", "Quitarse la tobillera", "Tirar a tornozeleira", "Снять браслет с ноги" } },
        { "装上脚环", new[] { "裝上腳環", "Put on anklet", "アンクレットをつける", "발목 장식 달기", "Mettre le bracelet de cheville", "Fußkettchen anlegen", "Ponerse la tobillera", "Colocar a tornozeleira", "Надеть браслет на ногу" } },
        { "凉鞋", new[] { "涼鞋", "Sandals", "サンダル", "샌들", "Sandales", "Sandalen", "Sandalias", "Sandálias", "Сандалии" } },
        { "轻点凉鞋或向外拖动即可脱下。轻点水面上的凉鞋，或将它拖回原脚即可穿上。", new[] { "輕點涼鞋或向外拖動即可脫下。輕點水面上的涼鞋，或將它拖回原腳即可穿上。", "Tap a sandal or drag it outwards to remove it. Tap it on the water or drag it back to the same foot to put it on.", "サンダルをタップまたは外側にドラッグすると脱げます。水面のサンダルをタップするか、元の足にドラッグすると履けます。", "샌들을 누르거나 바깥쪽으로 드래그하면 벗길 수 있습니다. 물 위의 샌들을 누르거나 원래 발로 드래그하면 다시 신길 수 있습니다.", "Touchez une sandale ou faites-la glisser vers l’extérieur pour la retirer. Touchez-la sur l’eau ou ramenez-la sur le même pied pour la remettre.", "Tippe auf eine Sandale oder ziehe sie nach außen, um sie auszuziehen. Tippe sie auf dem Wasser an oder ziehe sie zurück zum selben Fuß, um sie wieder anzuziehen.", "Toca una sandalia o arrástrala hacia fuera para quitarla. Tócala en el agua o arrástrala de vuelta al mismo pie para ponerla de nuevo.", "Toque na sandália ou arraste-a para fora para tirá-la. Toque nela na água ou arraste-a de volta ao mesmo pé para calçá-la.", "Коснитесь сандалии или потяните её наружу, чтобы снять. Чтобы надеть её, коснитесь сандалии на воде или перетащите её обратно на ту же ногу." } },
        { "雨滴与描边", new[] { "雨滴與描邊", "Rain and outlines", "雨と輪郭線", "빗방울과 윤곽선", "Pluie et contours", "Regen und Konturen", "Lluvia y contornos", "Chuva e contornos", "Дождь и контуры" } },
        { "用「雨滴」旁的开关开启效果，点「雨滴」调节水珠和水痕。在「光照」中切换描边。", new[] { "用「雨滴」旁的開關開啟效果，點「雨滴」調整水珠和水痕。在「光照」中切換描邊。", "Use the switch beside Rain to turn it on. Tap Rain to adjust droplets and trails. Toggle Outline under Lighting.", "「雨」の横のスイッチで有効にし、「雨」をタップすると水滴や水の跡を調整できます。「照明」で輪郭線を切り替えます。", "빗방울 옆 스위치로 효과를 켜고 빗방울을 눌러 물방울과 물자국을 조절하세요. 조명에서 윤곽선을 켜거나 끌 수 있습니다.", "Activez la pluie avec l’interrupteur à côté de Pluie. Touchez Pluie pour régler les gouttes et les traces. Activez ou désactivez Contour dans Éclairage.", "Schalte den Regen mit dem Schalter neben „Regen“ ein. Tippe auf „Regen“, um Tropfen und Spuren anzupassen. Unter „Beleuchtung“ kannst du die Kontur umschalten.", "Usa el interruptor junto a Lluvia para activarla. Toca Lluvia para ajustar las gotas y los rastros. Activa o desactiva Contorno en Iluminación.", "Use o interruptor ao lado de Chuva para ativá-la. Toque em Chuva para ajustar gotas e rastros. Ative ou desative Contorno em Iluminação.", "Включите эффект переключателем рядом с надписью «Дождь». Нажмите на надпись, чтобы настроить капли и потёки. Переключатель «Контур» находится в разделе «Освещение»." } },
        { "拖动织物", new[] { "拖曳布料", "Fabric", "布の操作", "옷감 조작", "Tissu", "Stoff", "Tela", "Tecido", "Ткань" } },
        { "切换丝袜", new[] { "切換絲襪", "Change stockings", "ストッキングの切り替え", "스타킹 변경", "Changer de bas", "Strümpfe wechseln", "Cambiar de medias", "Trocar de meias", "Смена чулок" } },
        { "拍照", new[] { "拍照", "Screenshots", "撮影", "스크린샷", "Captures", "Screenshots", "Capturas", "Capturas", "Снимки" } },
        { "左键横拖空白处转动角色，右键环绕，中键平移，滚轮缩放。双击空白处复位。", new[] { "左鍵橫拖空白處轉動角色，右鍵環繞，中鍵平移，滾輪縮放。按兩下空白處重設視角。", "Drag empty space to turn. Right-drag to orbit, middle-drag to pan, scroll to zoom. Double-click empty space to reset.", "余白を横にドラッグして回転。右ドラッグで周回、中ドラッグで移動、ホイールでズーム。余白をダブルクリックでリセット。", "빈 곳을 좌우로 드래그해 회전하세요. 오른쪽 버튼으로 시점 회전, 휠 버튼으로 이동, 휠로 확대·축소합니다. 빈 곳을 두 번 클릭하면 초기화됩니다.", "Faites glisser le fond pour tourner le personnage. Bouton droit pour orbiter, bouton central pour déplacer la vue, molette pour zoomer. Double-cliquez sur le fond pour réinitialiser.", "Am Hintergrund ziehen zum Drehen. Rechts ziehen zum Umkreisen, mit der mittleren Taste verschieben, mit dem Mausrad zoomen. Doppelklick auf den Hintergrund setzt die Ansicht zurück.", "Arrastra el fondo para girar al personaje. Usa el botón derecho para orbitar, el central para desplazar la cámara y la rueda para acercar o alejar. Haz doble clic en el fondo para restablecer la vista.", "Arraste o fundo para girar o personagem. Use o botão direito para orbitar, o do meio para mover a câmera e a roda para ajustar o zoom. Clique duas vezes no fundo para redefinir a visão.", "Тяните фон вбок, чтобы повернуть персонажа. Правая кнопка вращает камеру, средняя сдвигает её, колесо меняет масштаб. Дважды нажмите на фон для сброса." } },
        { "刻晴的裙摆可按 F 固定。八重神子的头发、袖口、裙摆和饰品可按住拖动，松开会自然回弹。Ctrl + Z 撤销破损。", new[] { "按 F 固定刻晴的裙襬。可拖曳八重神子的頭髮、袖口、裙襬與飾品，放開會自然回彈。Ctrl + Z 復原破損。", "F pins Keqing’s skirt. Drag Yae Miko’s hair, cuffs, skirt or accessories and release to let them spring back. Ctrl + Z undoes damage.", "F で刻晴の裾を固定。八重神子の髪、袖口、裾、飾りはドラッグして離すと戻ります。Ctrl + Z で破れを元に戻せます。", "F 키로 각청의 치맛자락을 고정하세요. 야에 미코의 머리카락, 소매, 치맛자락과 장식은 끌다 놓으면 돌아옵니다. Ctrl + Z로 손상을 되돌립니다.", "F épingle la jupe de Keqing. Tirez sur les cheveux, les manches, la jupe ou les accessoires de Yae Miko et relâchez pour les laisser revenir en place. Ctrl + Z annule une déchirure.", "F fixiert Keqings Rock. Ziehe an Yae Mikos Haaren, Ärmeln, Rock oder Schmuck. Beim Loslassen federn sie zurück. Strg + Z macht einen Riss rückgängig.", "F fija la falda de Keching. Arrastra el pelo, los puños, la falda o los accesorios de Yae Miko y suéltalos para que vuelvan a su sitio. Ctrl + Z deshace una rotura.", "F prende a saia de Keqing. Arraste o cabelo, os punhos, a saia ou os acessórios de Yae Miko e solte para que voltem ao lugar. Ctrl + Z desfaz um rasgo.", "F закрепляет юбку Кэ Цин. Потяните волосы, манжеты, юбку или украшения Яэ Мико и отпустите. Они вернутся на место. Ctrl + Z отменяет разрыв." } },
        { "按住袜口向下拖过脚尖，松手抛出。穿回时，把丝袜拖到原脚的脚尖，按住继续往上拉。松手可停在半途，再抓住袜口调整。", new[] { "按住襪口往下拖過腳尖，放開拋出。穿回時，將絲襪拖到原腳的腳尖，按住繼續往上拉。放開可停在半途，再抓住襪口調整。", "Pull the cuff past the toes and release to toss. Drag the stocking back to the same toes, then keep holding and pull up. Release to stop, or grab the cuff again to adjust.", "履き口をつまんでつま先を越えるまで下に引き、離すと投げられます。元の足のつま先に戻し、そのまま上に引いてください。途中で離して止め、またつまんで調整できます。", "밴드를 발끝 너머로 당긴 뒤 놓으면 던질 수 있어요. 원래 발끝으로 끌어와 누른 채 위로 올리세요. 중간에 놓고 다시 잡아 조절할 수 있어요.", "Tirez le bord au-delà des orteils et relâchez pour lancer le bas. Ramenez-le aux mêmes orteils et, sans lâcher, tirez vers le haut. Relâchez pour arrêter. Reprenez le bord pour ajuster.", "Ziehe den Bund über die Zehen und lass los, um den Strumpf zu werfen. Ziehe ihn zu denselben Zehen zurück und halte ihn beim Hochziehen fest. Lass los, um anzuhalten. Greife den Bund erneut zum Anpassen.", "Baja el borde más allá de los dedos y suelta para lanzar la media. Llévala a los dedos del mismo pie y, sin soltarla, tira hacia arriba. Suelta para parar y vuelve a tomar el borde para ajustarla.", "Puxe a borda até passar dos dedos e solte para lançar a meia. Arraste-a de volta aos dedos do mesmo pé e, sem soltar, puxe para cima. Solte para parar e segure a borda de novo para ajustar.", "Стяните чулок за край до кончиков пальцев и отпустите, чтобы бросить. Верните его к пальцам той же ноги и, не отпуская, тяните вверх. Отпустите, чтобы остановиться, и снова возьмитесь за край для регулировки." } },
        { "点选款式穿上丝袜，再点同一款即可脱下。上下拖动过膝袜口可调节高度，拖过脚踝后松手可单独脱下一只。", new[] { "點選款式穿上絲襪，再點同一款即可脫下。上下拖曳過膝襪口可調整高度，拖過腳踝後放開可單獨脫下一隻。", "Select a style to wear it. Select it again to take it off. Drag a band to adjust its height or pull it past the ankle and release to remove one stocking.", "柄を選ぶと着用し、もう一度選ぶと脱げます。履き口を上下にドラッグして高さを調整し、足首より下で離すと片側だけ脱げます。", "스타일을 선택하면 착용하고 다시 선택하면 벗습니다. 밴드를 위아래로 끌어 높이를 조절하거나 발목 아래까지 끌어 놓으면 한쪽만 벗을 수 있습니다.", "Sélectionnez un modèle pour l’enfiler et touchez-le à nouveau pour le retirer. Faites glisser le bord pour ajuster la hauteur. Relâchez sous la cheville pour retirer un seul bas.", "Zum Anziehen einen Stil wählen, zum Ausziehen erneut antippen. Den Bund auf die gewünschte Höhe ziehen oder unterhalb des Knöchels loslassen, um einen Strumpf auszuziehen.", "Elige un modelo para ponértelo y vuelve a tocarlo para quitártelo. Arrastra la banda para ajustar la altura o suéltala por debajo del tobillo para quitar una sola media.", "Escolha um modelo para vestir e toque nele de novo para tirar. Arraste a faixa para ajustar a altura ou solte abaixo do tornozelo para tirar só uma meia.", "Выберите модель, чтобы надеть чулки. Нажмите ещё раз, чтобы снять их. Потяните край вверх или вниз, чтобы изменить высоту. Отпустите ниже щиколотки, чтобы снять один чулок." } },
        { "按 P 保存干净的 PNG，按 H 隐藏或显示界面。", new[] { "按 P 儲存不含介面的 PNG，按 H 隱藏或顯示介面。", "P saves a PNG without the UI. H toggles the UI.", "P で UI なしの PNG を保存。H で UI の表示を切り替えます。", "P 키로 UI 없는 PNG를 저장하고 H 키로 UI를 숨기거나 표시합니다.", "P enregistre un PNG sans interface. H affiche ou masque l’interface.", "P speichert ein PNG ohne Oberfläche. H blendet die Oberfläche ein oder aus.", "P guarda un PNG sin interfaz. H muestra u oculta la interfaz.", "P salva um PNG sem a interface. H exibe ou oculta a interface.", "P сохраняет PNG без интерфейса. H скрывает или показывает интерфейс." } },
        { "反馈内容", new[] { "回饋內容", "Your feedback", "内容", "의견", "Votre avis", "Deine Nachricht", "Tu comentario", "Seu comentário", "Сообщение" } },
        { "请描述遇到的问题或建议", new[] { "請描述遇到的問題或建議", "Describe a problem or suggest an improvement", "問題やご提案をお書きください", "문제나 제안 사항을 적어 주세요", "Décrivez le problème ou proposez une amélioration", "Beschreibe das Problem oder schlage eine Verbesserung vor", "Describe el problema o sugiere una mejora", "Descreva o problema ou sugira uma melhoria", "Опишите проблему или предложите улучшение" } },
        { "发送反馈", new[] { "送出回饋", "Send feedback", "送信", "보내기", "Envoyer", "Senden", "Enviar", "Enviar", "Отправить" } },
        { "打开邮件草稿", new[] { "開啟郵件草稿", "Draft email", "メールを作成", "이메일 작성", "Écrire un e-mail", "E-Mail erstellen", "Crear correo", "Criar e-mail", "Создать письмо" } },
        { "角色展示问题反馈", new[] { "角色展示意見回饋", "Silk & Shade feedback", "Silk & Shade へのご意見", "Silk & Shade 의견", "Avis sur Silk & Shade", "Feedback zu Silk & Shade", "Comentarios sobre Silk & Shade", "Comentários sobre Silk & Shade", "Отзыв о Silk & Shade" } },
        { "填写后可打开邮件草稿。", new[] { "填寫後可開啟郵件草稿。", "Write a message to draft an email.", "入力後にメールを作成できます。", "입력 후 이메일을 작성할 수 있습니다.", "Écrivez votre message pour préparer un e-mail.", "Schreibe eine Nachricht für den E-Mail-Entwurf.", "Escribe tu mensaje para crear un correo.", "Escreva a mensagem para criar um e-mail.", "Введите текст, чтобы создать письмо." } },
        { "直接发送暂不可用，可打开邮件草稿。", new[] { "暫時無法直接傳送，請開啟郵件草稿。", "Sending unavailable. Draft an email instead.", "現在送信できません。メールをご利用ください。", "전송할 수 없습니다. 이메일을 이용하세요.", "Envoi indisponible. Utilisez l’e-mail.", "Versand nicht verfügbar. Nutze E-Mail.", "Envío no disponible. Usa el correo.", "Envio indisponível. Use o e-mail.", "Отправка недоступна. Создайте письмо." } },
        { "请输入反馈内容。", new[] { "請輸入回饋內容。", "Enter your feedback.", "内容を入力してください。", "의견을 입력하세요.", "Saisissez votre message.", "Gib eine Nachricht ein.", "Escribe tu comentario.", "Digite seu comentário.", "Введите сообщение." } },
        { "正在发送…", new[] { "傳送中…", "Sending…", "送信中…", "보내는 중…", "Envoi…", "Wird gesendet…", "Enviando…", "Enviando…", "Отправка…" } },
        { "反馈已发送。", new[] { "回饋已送出。", "Feedback sent.", "送信しました。", "전송했습니다.", "Message envoyé.", "Nachricht gesendet.", "Comentario enviado.", "Comentário enviado.", "Сообщение отправлено." } },
        { "发送太频繁，请稍后再试。", new[] { "傳送次數過多，請稍後再試。", "Too many attempts. Try again later.", "しばらくしてから再試行してください。", "잠시 후 다시 시도하세요.", "Trop de tentatives. Réessayez plus tard.", "Zu viele Versuche. Bitte später erneut versuchen.", "Demasiados intentos. Inténtalo más tarde.", "Muitas tentativas. Tente mais tarde.", "Слишком много попыток. Повторите позже." } },
        { "发送失败，反馈已保留。", new[] { "傳送失敗，已保留內容。", "Send failed. Your message is still here.", "送信失敗。入力内容は残っています。", "전송 실패. 입력 내용은 유지됩니다.", "Échec de l’envoi. Le texte est conservé.", "Senden fehlgeschlagen. Text bleibt erhalten.", "No se pudo enviar. Se conserva el texto.", "Falha no envio. O texto foi mantido.", "Сбой отправки. Текст сохранён." } },
        { "未收到发送结果，反馈已保留。", new[] { "尚未確認送出，已保留內容。", "Delivery unconfirmed. Your message is still here.", "送信を確認できません。入力内容は残っています。", "전송 미확인. 입력 내용은 유지됩니다.", "Envoi non confirmé. Le texte est conservé.", "Versand unbestätigt. Text bleibt erhalten.", "Envío sin confirmar. Se conserva el texto.", "Envio não confirmado. O texto foi mantido.", "Отправка не подтверждена. Текст сохранён." } },
    };
}
