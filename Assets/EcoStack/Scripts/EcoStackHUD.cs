using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace EcoStack
{
    public partial class EcoStackGame
    {
        static readonly string[] ControlLabels = { "Adelante", "Atrás", "Izquierda", "Derecha", "Saltar", "Recargar", "Esquivar", "Pulso", "Arma 1", "Arma 2", "Escudo", "Misil" };
        static readonly string[] OptionsTabs = { "Audio y pantalla", "Controles" };
        private GUIStyle panelStyle;
        private GUIStyle titleCenterStyle;
        private GUIStyle richTextStyle;
        private GUIStyle richButtonStyle;
        private GUIStyle shopTitleStyle;
        private GUIStyle shopDetailStyle;
        private GUIStyle shopPriceStyle;
        private Texture2D panelBgTex;
        private Texture2D darkOverlayTex;

        void InitCustomStyles()
        {
            if (panelStyle != null) return;

            panelBgTex = MakeSolidTex(new Color(0.06f, 0.09f, 0.13f, 0.92f));
            darkOverlayTex = MakeSolidTex(new Color(0.02f, 0.04f, 0.06f, 0.78f));

            heading = new GUIStyle(GUI.skin.label)
            {
                fontSize = 23,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                richText = true
            };

            titleCenterStyle = new GUIStyle(heading)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 26
            };

            text = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                wordWrap = true,
                richText = true
            };

            richTextStyle = new GUIStyle(text)
            {
                alignment = TextAnchor.MiddleCenter
            };

            button = new GUIStyle(GUI.skin.button)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                richText = true,
                padding = new RectOffset(12, 12, 8, 8)
            };

            richButtonStyle = new GUIStyle(button)
            {
                fontSize = 18
            };

            shopTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                richText = true
            };
            shopDetailStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                richText = true
            };
            shopPriceStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                richText = true,
                alignment = TextAnchor.MiddleCenter
            };

            panelStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(18, 18, 16, 16)
            };
            panelStyle.normal.background = panelBgTex;
        }

        Texture2D MakeSolidTex(Color col)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, col);
            tex.Apply();
            return tex;
        }

        void DrawStyledPanel(Rect r, Color borderColor)
        {
            GUI.color = borderColor;
            GUI.DrawTexture(new Rect(r.x - 1.5f, r.y - 1.5f, r.width + 3f, r.height + 3f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Box(r, "", panelStyle);
        }

        void Bar(Rect area, float value, float max, Color color, string caption)
        {
            GUI.color = new Color(0.04f, 0.06f, 0.09f, 0.96f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = color;
            GUI.DrawTexture(new Rect(area.x + 2, area.y + 2, (area.width - 4) * Mathf.Clamp01(value / max), area.height - 4), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(area.x + 10, area.y + 1, area.width - 16, area.height), "<b>" + caption + "</b>", text);
        }

        void FillShopRect(Rect area, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void DrawShopIcon(Rect area, int type, Color accent)
        {
            FillShopRect(area, new Color(accent.r * .2f, accent.g * .2f, accent.b * .2f, .95f));
            GUI.color = accent;

            if (type == 0)
            {
                for (int i = 0; i < 3; i++)
                    GUI.DrawTexture(new Rect(area.x + 8, area.y + 10 + i * 8, area.width - 16 - i * 4, 4), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(area.x + area.width - 13, area.y + 8, 3, 22), Texture2D.whiteTexture);
            }
            else if (type == 1)
            {
                GUI.DrawTexture(new Rect(area.x + 8, area.y + 20, area.width - 18, 5), Texture2D.whiteTexture);
                DrawShopStroke(new Vector2(area.x + area.width - 17, area.y + 10), new Vector2(area.x + area.width - 8, area.y + 22), 4);
                DrawShopStroke(new Vector2(area.x + area.width - 8, area.y + 22), new Vector2(area.x + area.width - 17, area.y + 34), 4);
            }
            else if (type == 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    float width = i == 0 ? 16 : i == 1 ? 24 : i == 2 ? 20 : i == 3 ? 12 : 4;
                    GUI.DrawTexture(new Rect(area.center.x - width * .5f, area.y + 7 + i * 5, width, 4), Texture2D.whiteTexture);
                }
            }
            else
            {
                GUI.DrawTexture(new Rect(area.x + 8, area.center.y - 2, area.width - 16, 4), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(area.center.x - 2, area.y + 8, 4, area.height - 16), Texture2D.whiteTexture);
                FillShopRect(new Rect(area.center.x - 4, area.center.y - 4, 8, 8), Color.white);
            }

            GUI.color = Color.white;
        }

        void DrawShopStroke(Vector2 start, Vector2 end, float width)
        {
            Vector2 delta = end - start;
            Matrix4x4 oldMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, start);
            GUI.DrawTexture(new Rect(start.x, start.y - width * .5f, delta.magnitude, width), Texture2D.whiteTexture);
            GUI.matrix = oldMatrix;
        }

        void DrawUpgradeCard(Rect area, int type)
        {
            int level = type == 0 ? data.capacityLevel :
                type == 1 ? data.speedLevel :
                type == 2 ? data.shields : data.weaponLevel;
            int maximum = UpgradeLimit(type);
            int price = level < maximum ? UpgradePrice(type,level) : 0;
            bool atMaximum = level >= maximum;
            bool canBuy = !atMaximum && data.coins >= price;
            Color accent = type == 0 ? new Color(.25f, .85f, .55f) :
                type == 1 ? new Color(.25f, .72f, 1f) :
                type == 2 ? new Color(.2f, .85f, .95f) : new Color(1f, .65f, .25f);
            string title = type == 0 ? "Mochila de rescate" :
                type == 1 ? "Impulso de velocidad" :
                type == 2 ? "Escudo protector" : "Potencia de armas";
            string detail = type == 0 ? "Aumenta la carga en 1 animal" :
                type == 1 ? "Aumenta la velocidad en 0,8" :
                type == 2 ? "Bloquea un impacto en combate" : "Aumenta el daño de ambas armas";

            FillShopRect(area, new Color(.035f, .065f, .085f, .96f));
            DrawShopIcon(new Rect(area.x + 9, area.y + 10, 42, 42), type, accent);
            GUI.Label(new Rect(area.x + 60, area.y + 7, area.width - 160, 20), title, shopTitleStyle);
            GUI.Label(new Rect(area.x + 60, area.y + 28, area.width - 160, 18), detail, shopDetailStyle);
            GUI.Label(new Rect(area.x + 60, area.y + 49, 100, 16), "Nivel " + level + " / " + maximum, shopDetailStyle);
            for (int i = 0; i < maximum; i++)
                FillShopRect(new Rect(area.x + 132 + i * 9, area.y + 55, 6, 5),
                    i < level ? accent : new Color(.22f, .28f, .31f));

            Rect buyRect = new Rect(area.x + area.width - 91, area.y + 16, 82, 40);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && canBuy;
            GUI.color = canBuy ? Color.white : new Color(.65f, .68f, .7f);
            string priceLabel = atMaximum ? "AL MÁXIMO" : price + " EC";
            if (GUI.Button(buyRect, priceLabel, shopPriceStyle)) Buy(type);
            GUI.color = Color.white;
            GUI.enabled = wasEnabled;
        }

        string BindingName(int binding)
        {
#if ENABLE_INPUT_SYSTEM
            return ((Key)GetBinding(binding)).ToString();
#else
            return ((KeyCode)GetBinding(binding)).ToString();
#endif
        }

        string BindingLabel(int binding)
        {
            return pendingRebind == binding
                ? ControlLabels[binding] + ": Presiona una tecla"
                : ControlLabels[binding] + ": " + BindingName(binding);
        }

        void DrawAbilityHotbar()
        {
            Rect bar=new Rect(380,559,330,75);
            DrawStyledPanel(bar,new Color(.12f,.55f,.8f,.75f));
            string[] names={"ESCUDO","MISIL","PULSO"};
            int[] bindings={10,11,7};
            int[] costs={20,30,40};
            Color[] accents={Color.cyan,new Color(1,.48f,.08f),new Color(.75f,.35f,1)};
            for(int i=0;i<names.Length;i++)
            {
                Rect slot=new Rect(bar.x+10+i*103,bar.y+9,98,56);
                Color accent=accents[i];
                Color fill=energy>=costs[i]
                    ? new Color(accent.r*.24f,accent.g*.24f,accent.b*.24f,.96f)
                    : new Color(.07f,.09f,.12f,.94f);
                GUI.color=fill;
                GUI.DrawTexture(slot,Texture2D.whiteTexture);
                GUI.color=Color.white;
                GUI.Label(new Rect(slot.x+7,slot.y+5,slot.width-12,20),
                    "<color=#"+ColorUtility.ToHtmlStringRGB(accent)+"><b>"+names[i]+"</b></color>",shopTitleStyle);
                GUI.Label(new Rect(slot.x+7,slot.y+29,slot.width-12,18),
                    "<color=#ECF0F1>"+BindingName(bindings[i])+"  "+costs[i]+" EN</color>",shopDetailStyle);
                if(!InSanctuary && GUI.Button(slot,GUIContent.none,GUIStyle.none)) queuedAbility=i;
            }
        }

        void CombatGUI()
        {
            if (data == null || player == null) return;
            InitCustomStyles();

            Matrix4x4 oldMatrix = GUI.matrix;
            float scale = Mathf.Max(.1f, Mathf.Min(Screen.width / 1100f, Screen.height / 700f));
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);

            // Panel Superior Izquierdo: Estado del Rescatista
            DrawStyledPanel(new Rect(15, 15, 360, 192), new Color(0.18f, 0.75f, 0.45f, 0.55f));
            GUI.Label(new Rect(28, 22, 335, 34), "<color=#2ECC71>ECO-STACK</color> <color=#95A5A6>/</color> <color=#ECF0F1>RESCATE</color>", heading);
            Bar(new Rect(28, 62, 330, 26), health, 100, new Color(0.16f, 0.68f, 0.36f), "VIDA   " + Mathf.CeilToInt(health) + " / 100");
            Bar(new Rect(28, 94, 330, 24), energy, 100, new Color(0.12f, 0.55f, 0.85f), "PULSO  " + Mathf.FloorToInt(energy) + " / 100");
            GUI.Label(new Rect(28, 124, 330, 24), "<color=#BDC3C7>Arma:</color> <b>" + WeaponName + "</b>  <color=#00E5FF>" + ammunition[weapon] + " / " + Magazine + "</color>", text);
            GUI.Label(new Rect(28, 149, 330, 24), reloadAt > 0
                ? "<color=#FF9F43><b>RECARGANDO ARMA…</b></color>"
                : "<color=#F1C40F><b>Monedas: " + data.coins + "</b></color>    <color=#00E5FF><b>Escudos: " + data.shields + "</b></color>", text);
            GUI.Label(new Rect(28, 174, 330, 24), "<color=#2ECC71>Animales: <b>" + stack.Count + " / " + Capacity + "</b></color>   <color=#7F8C8D>|</color>   <color=#E74C3C>Bajas: <b>" + destroyed + "</b></color>", text);

            // Panel Superior Derecho: Objetivos de Misión
            DrawStyledPanel(new Rect(720, 15, 365, 130), new Color(0.18f, 0.75f, 0.45f, 0.55f));
            GUI.Label(new Rect(735, 22, 340, 32), "<color=#2ECC71>OBJETIVOS DE MISIÓN</color>", heading);
            string nucleoEstado = bossDefeated ? "<color=#2ECC71><b>DESTRUIDO</b></color>" : "<color=#FF5733><b>ACTIVO</b></color>";
            string nextStep = stack.Count > 0
                ? "Lleva " + stack.Count + " animales al santuario."
                : sessionRescues < 8
                    ? "Rescata animales y sigue el marcador."
                    : !bossDefeated
                        ? "Sigue el marcador hasta el Núcleo."
                        : "Vuelve al santuario para terminar.";
            GUI.Label(new Rect(735, 56, 340, 82),
                "• Rescatados: <color=#F1C40F><b>" + sessionRescues + " / 8</b></color>\n" +
                "• Núcleo central: " + nucleoEstado + "\n" +
                "<color=#00E5FF>Siguiente:</color> <color=#BDC3C7>" + nextStep + "</color>", text);

            // Barra de Vida del Jefe (Núcleo)
            foreach (Enemy boss in enemies)
                if (boss.kind == 3 && !boss.dead && Vector3.Distance(player.position, boss.view.position) < 32)
                    Bar(new Rect(390, 22, 315, 28), boss.health, boss.maximum, new Color(0.85f, 0.2f, 0.16f), boss.health < boss.maximum / 2 ? "NÚCLEO · FASE 2" : "NÚCLEO · FASE 1");

            // Indicador de Zona (oculto durante menús centrales para evitar superposición)
            if (!SimulationStopped)
            {
                DrawStyledPanel(new Rect(15, 216, 360, 56), InSanctuary ? new Color(0.18f, 0.8f, 0.44f, 0.5f) : new Color(0.9f, 0.3f, 0.23f, 0.5f));
                GUI.Label(new Rect(26, 222, 340, 48), InSanctuary
                    ? "<color=#2ECC71><b>SANTUARIO</b></color> · Curación automática\n<color=#F1C40F>Pisa los círculos amarillos para cobrar.</color>"
                    : "<color=#FF6B6B><b>FÁBRICA</b></color> · Zona hostil\n<color=#BDC3C7>Luz roja sobre enemigo = ataque inminente.</color>", text);
                DrawAbilityHotbar();
            }

            // Barra Inferior de Controles
            DrawStyledPanel(new Rect(15, 642, 1070, 46), new Color(0.3f, 0.45f, 0.55f, 0.45f));
            GUI.Label(new Rect(26, 646, 1050, 40),
                "<color=#00E5FF><b>" + BindingName(0) + "/" + BindingName(1) + "/" + BindingName(2) + "/" + BindingName(3) + "</b></color>: mover   " +
                "<color=#00E5FF><b>" + BindingName(4) + "</b></color>: salto   <color=#00E5FF><b>Ratón</b></color>: apuntar/disparar   " +
                "<color=#00E5FF><b>" + BindingName(8) + "/" + BindingName(9) + "</b></color>: arma   <color=#00E5FF><b>" + BindingName(5) + "</b></color>: recarga\n" +
                "<color=#00E5FF><b>" + BindingName(7) + " / Clic der.</b></color>: pulso   <color=#00E5FF><b>" + BindingName(10) +
                "</b></color>: escudo   <color=#00E5FF><b>" + BindingName(11) + "</b></color>: misil   <color=#00E5FF><b>" + BindingName(6) +
                "</b></color>: esquiva   <color=#F1C40F><b>Esc</b></color>: pausa", text);

            // Notificaciones Flotantes
            if (gameTime < messageUntil)
            {
                DrawStyledPanel(new Rect(225, 501, 650, 52), new Color(0.95f, 0.77f, 0.06f, 0.7f));
                GUI.Label(new Rect(237, 507, 626, 40), "<color=#F1C40F><b>" + message + "</b></color>", richTextStyle);
            }

            // Barras de Enemigos y Mira en Combate
            if (!SimulationStopped)
            {
                Camera cam = cameraTransform.GetComponent<Camera>();
                foreach (Enemy e in enemies)
                {
                    if (e.dead || Vector3.Distance(player.position, e.view.position) > 30) continue;
                    Vector3 screen = cam.WorldToScreenPoint(e.view.position + Vector3.up * (e.kind == 3 ? 2.7f : 1.2f));
                    if (screen.z <= 0) continue;
                    float x = screen.x / scale, y = (Screen.height - screen.y) / scale;
                    if (y < 150 || y > 560 || x < 50 || x > 1050) continue;
                    Bar(new Rect(x - 60, y, 120, 23), e.health, e.maximum, e.stunUntil > gameTime ? Color.cyan : new Color(0.85f, 0.22f, 0.18f), e.kind == 3 ? "NÚCLEO" : e.kind == 2 ? "TORRETA" : e.kind == 1 ? "DRON" : "ROBOT");
                }
                Vector3 aim = cam.WorldToScreenPoint(aimPoint);
                if (aim.z > 0) GUI.Label(new Rect(aim.x / scale - 10, (Screen.height - aim.y) / scale - 15, 30, 30), "<color=#00E5FF>+</color>", heading);
            }

            // Tienda de mejoras del santuario.
            if (InSanctuary && !SimulationStopped)
            {
                DrawStyledPanel(new Rect(705, 155, 380, 465), new Color(0.95f, 0.77f, 0.06f, 0.65f));
                GUI.Label(new Rect(721, 163, 235, 27), "<color=#F1C40F>TALLER DEL SANTUARIO</color>", heading);
                FillShopRect(new Rect(721, 193, 348, 31), new Color(.04f, .1f, .1f, .95f));
                GUI.Label(new Rect(734, 197, 320, 24),
                    "<color=#F1C40F>●</color>  Eco-Coins disponibles: <b>" + data.coins + "</b>", text);

                for (int type = 0; type < 4; type++)
                    DrawUpgradeCard(new Rect(721, 231 + type * 77, 348, 70), type);

                if (GUI.Button(new Rect(721, 544, 348, 38),
                    "<color=#2ECC71>VOLVER A LA FÁBRICA</color>", shopPriceStyle))
                {
                    controller.enabled = false; player.position = playerStart; controller.enabled = true; verticalSpeed = 0;
                    damageUntil = gameTime + 2; ammunition[0] = 12; ammunition[1] = 24; reloadAt = 0;
                }
                GUI.Label(new Rect(724, 584, 342, 22),
                    "<color=#BDC3C7>Recoge las monedas en los círculos de los recintos.</color>", shopDetailStyle);
            }

            // Pantallas Modales (Briefing, Derrota, Victoria, Pausa)
            if (SimulationStopped)
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width / scale, Screen.height / scale), darkOverlayTex);

                bool pauseOptions = !briefing && !defeated && !victoryScreen;
                Rect modalRect = pauseOptions
                    ? new Rect(250, 55, 600, 590)
                    : new Rect(290, 155, 520, 455);
                Color modalBorder = defeated ? new Color(0.9f, 0.25f, 0.2f, 0.8f) : new Color(0.18f, 0.8f, 0.44f, 0.8f);
                DrawStyledPanel(modalRect, modalBorder);

                GUILayout.BeginArea(new Rect(modalRect.x + 22, modalRect.y + 18, modalRect.width - 44, modalRect.height - 36));
                if (briefing)
                {
                    GUILayout.Label("<color=#2ECC71>OPERACIÓN ECO-STACK</color>", titleCenterStyle);
                    GUILayout.Space(10);
                    GUILayout.Label(
                        "<b>1.</b> Toca a los animales y llévalos al santuario para entregarlos.\n" +
                        "<b>2.</b> Rescata 8 y destruye el Núcleo; el marcador amarillo te guía.\n" +
                        "<b>3.</b> Regresa al santuario para completar la misión y cobrar.", text);
                    GUILayout.Space(10);
                    GUILayout.Label("<color=#00E5FF><b>Dificultad</b></color> <color=#95A5A6>(modifica el daño recibido)</color>", text);
                    GUILayout.Space(4);
                    difficulty = GUILayout.Toolbar(difficulty, new string[] { "<color=#2ECC71>Fácil</color>", "<color=#F1C40F>Normal</color>", "<color=#FF6B6B>Difícil</color>" }, button, GUILayout.Height(40));
                    GUILayout.Space(10);
                    GUILayout.Label("<color=#BDC3C7>WASD mover · Espacio saltar · Ratón apuntar/disparar · 1/2 arma · R recargar · Q pulso · E escudo · F misil · Shift esquivar · Esc pausa.</color>", text);
                    GUILayout.Space(12);
                    if (GUILayout.Button("<color=#2ECC71>▶   INICIAR MISIÓN</color>", richButtonStyle, GUILayout.Height(56))) { briefing = false; damageUntil = gameTime + 2; }
                }
                else if (defeated)
                {
                    GUILayout.Label("<color=#FF6B6B>RESCATISTA FUERA DE COMBATE</color>", titleCenterStyle);
                    GUILayout.Space(12);
                    GUILayout.Label(defeatCause + ".\n<color=#F1C40F>Penalización: hasta 10 monedas.</color> Conservas tus rescates, mejoras y monedas restantes.", text);
                    GUILayout.Space(20);
                    if (GUILayout.Button(checkpoint ? "<color=#2ECC71>Reintentar desde el santuario</color>" : "<color=#2ECC71>Reintentar desde la entrada</color>", richButtonStyle, GUILayout.Height(56))) RetryCombat();
                }
                else if (victoryScreen)
                {
                    GUILayout.Label("<color=#2ECC71>¡MISIÓN COMPLETADA!</color>", titleCenterStyle);
                    GUILayout.Space(12);
                    GUILayout.Label("Rescataste <color=#F1C40F><b>" + sessionRescues + " animales</b></color> y destruiste el Núcleo.\nLa primera victoria otorga <color=#F1C40F><b>250 monedas</b></color>. Puedes seguir ampliando tu santuario.", text);
                    GUILayout.Space(20);
                    if (GUILayout.Button("<color=#2ECC71>Continuar jugando</color>", richButtonStyle, GUILayout.Height(56))) victoryScreen = false;
                }
                else
                {
                    GUILayout.Label("<color=#00E5FF>PAUSA</color>", titleCenterStyle);
                    GUILayout.Space(10);
                    if (GUILayout.Button("<color=#2ECC71>Continuar</color>", button, GUILayout.Height(44))) paused = false;
                    GUILayout.Space(4);
                    if (GUILayout.Button("Guardar progreso", button, GUILayout.Height(44))) { Save(); Notify("Progreso guardado."); }
                    GUILayout.Space(4);
                    if (GUILayout.Button("<color=#FF9F43>Borrar progreso y empezar de cero</color>", button, GUILayout.Height(44))) confirmReset = true;
                    if (confirmReset && GUILayout.Button("<color=#FF5733>Confirmar borrado definitivo</color>", button, GUILayout.Height(44))) ResetProgress();
                    GUILayout.Space(10);
                    optionsTab = GUILayout.Toolbar(optionsTab, OptionsTabs, button, GUILayout.Height(34));
                    GUILayout.Space(8);
                    if (optionsTab == 0)
                    {
                        GUILayout.Label("<b>Música:</b> <color=#00E5FF>" + Mathf.RoundToInt(data.musicVolume * 100f) + "%</color>", text);
                        data.musicVolume = GUILayout.HorizontalSlider(data.musicVolume, 0, 1);
                        if (musicAudioSource != null) musicAudioSource.volume = data.musicVolume;
                        GUILayout.Label("<b>Efectos:</b> <color=#00E5FF>" + Mathf.RoundToInt(data.effectsVolume * 100f) + "%</color>", text);
                        data.effectsVolume = GUILayout.HorizontalSlider(data.effectsVolume, 0, 1);
                        audioSource.volume = data.effectsVolume;
                        foreach(Enemy enemy in enemies)
                            if(enemy.soundSource!=null) enemy.soundSource.volume=data.effectsVolume;
                        GUILayout.Label("<b>Ayuda de apuntado:</b> <color=#00E5FF>" + Mathf.RoundToInt(data.aimAssist * 100f) + "%</color>", text);
                        data.aimAssist = GUILayout.HorizontalSlider(data.aimAssist, 0, 1);
                        bool fullscreen = GUILayout.Toggle(data.fullscreen, "Pantalla completa");
                        if (fullscreen != data.fullscreen)
                        {
                            data.fullscreen = fullscreen;
                            Screen.fullScreen = fullscreen;
                            Save();
                        }
                        if (GUILayout.Button("Guardar ajustes", button, GUILayout.Height(36)))
                        {
                            Save();
                            Notify("Ajustes guardados.");
                        }
                    }
                    else
                    {
                        for (int binding = 0; binding < 12; binding += 2)
                        {
                            GUILayout.BeginHorizontal();
                            int first = binding;
                            if (GUILayout.Button(BindingLabel(first), button, GUILayout.Height(34)))
                                BeginRebind(first);
                            int second = binding + 1;
                            if (GUILayout.Button(BindingLabel(second), button, GUILayout.Height(34)))
                                BeginRebind(second);
                            GUILayout.EndHorizontal();
                            GUILayout.Space(3);
                        }
                        if (GUILayout.Button("Restablecer controles predeterminados", button, GUILayout.Height(34)))
                        {
                            SetDefaultBindings(data);
                            pendingRebind = -1;
                            rebindMessage = "";
                            Save();
                        }
                        if (!string.IsNullOrEmpty(rebindMessage))
                            GUILayout.Label("<color=#BDC3C7>" + rebindMessage + "</color>", shopDetailStyle);
                        GUILayout.Label("<color=#BDC3C7>Las flechas también mueven al jugador.</color>", shopDetailStyle);
                    }
                    GUILayout.Space(6);
                    GUILayout.Label("<color=#95A5A6>El progreso y los ajustes se guardan en este dispositivo.</color>", shopDetailStyle);
                }
                GUILayout.EndArea();
            }

            if(damageFlash>.05f)
            {
                GUI.color=new Color(.9f,.08f,.08f,damageFlash*.38f);
                GUI.DrawTexture(new Rect(0,0,Screen.width/scale,Screen.height/scale),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
            if(hitFlash>.05f && cameraTransform!=null)
            {
                Vector3 aim=cameraTransform.GetComponent<Camera>().WorldToScreenPoint(aimPoint);
                if(aim.z>0)
                {
                    float x=aim.x/scale, y=(Screen.height-aim.y)/scale;
                    GUI.color=new Color(1,.85f,.2f,Mathf.Clamp01(hitFlash));
                    GUI.DrawTexture(new Rect(x-16,y-2,12,4),Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x+4,y-2,12,4),Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x-2,y-16,4,12),Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x-2,y+4,4,12),Texture2D.whiteTexture);
                    GUI.color=Color.white;
                }
            }

            GUI.matrix = oldMatrix;
            GUI.color = Color.white;
        }
    }
}
