using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EcoStack
{
    public partial class EcoStackGame
    {
        static readonly KeyCode[] LegacySpecialBindings = {
            KeyCode.Space, KeyCode.LeftShift, KeyCode.RightShift, KeyCode.Tab, KeyCode.Return,
            KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow
        };

        class Enemy
        {
            public Transform view;
            public AudioSource soundSource;
            public Vector3 home, target;
            public int kind, health, maximum;
            public float radius=.85f;
            public float attackAt, fireAt, stunUntil, soundAt;
            public bool warning, dead;
            public Transform warningLight;
            public Vector3 lastSeen;
            public float alertUntil, patrolUntil;
            public int patrolSide;
        }
        class Bolt
        {
            public Transform view;
            public Vector3 velocity;
            public int damage;
            public bool hostile;
            public bool missile;
            public Enemy target;
            public Transform missileModel;
            public TrailRenderer missileTrail;
            public float expires;
        }
        class Flash
        {
            public Transform view;
            public float expires;
        }
        class HealthHeart
        {
            public Transform view;
            public SphereCollider trigger;
            public Vector3 home;
            public float phase;
        }
        readonly List<Enemy> enemies = new List<Enemy>();
        readonly List<Bolt> bolts = new List<Bolt>();
        readonly List<Flash> flashes = new List<Flash>();
        readonly List<HealthHeart> healthHearts = new List<HealthHeart>();
        readonly Stack<Bolt> boltPool = new Stack<Bolt>();
        readonly Stack<Flash> flashPool = new Stack<Flash>();
        readonly RaycastHit[] raycastHits = new RaycastHit[64];
        readonly List<Transform> medicalPickups = new List<Transform>();
        float health=100, energy=100, nextShot, reloadAt, nextDash, dashUntil;
        float shieldUntil, nextShield, nextMissile, missileLauncherUntil;
        [SerializeField, Range(0,2)] int difficulty=1;
        bool briefing=true;
        int weapon, sessionRescues, destroyed;
        int[] ammunition = {12,24};
        int queuedAbility=-1;
        bool defeated, victoryScreen, bossDefeated, checkpoint, missionAwarded;
        Vector3 aimPoint;
        [SerializeField] Transform gun, muzzle;
        Transform shieldVisual, missileLauncher, missileMuzzle;
        Renderer[] standardGunRenderers;
        Material missileTrailMaterial;
        AudioClip shotSound, blastSound;
        string defeatCause="";
        public bool SimulationStopped { get { return paused || defeated || victoryScreen || briefing; } }
        int Magazine { get { return weapon==0?12:24; } }
        string WeaponName { get { return weapon==0?"Pistola de pulsos":"Rifle de energía"; } }

        void CreateShieldVisual()
        {
            Shader glassShader=Resources.Load<Shader>("EcoStackGlass");
            if(glassShader==null)
            {
                Debug.LogError("No se encontró el shader EcoStackGlass para el escudo.");
                return;
            }
            shieldVisual=Shape("Esfera del escudo azul",PrimitiveType.Sphere,new Vector3(0,.95f,0),new Vector3(2.2f,2.4f,2.2f),Color.cyan,player);
            Material glass=new Material(glassShader);
            glass.color=new Color(.06f,.46f,1f,.38f);
            materials.Add(glass);
            shieldVisual.GetComponent<Renderer>().sharedMaterial=glass;
            shieldVisual.gameObject.SetActive(false);
        }

        void CreateMissileLauncher()
        {
            if(gun==null)
            {
                Debug.LogError("No se encontró el arma del jugador para el lanzamisiles.");
                return;
            }
            standardGunRenderers=gun.GetComponentsInChildren<Renderer>(true);
            missileLauncher=new GameObject("Lanzamisiles").transform;
            missileLauncher.SetParent(gun,false);
            missileLauncher.localPosition=new Vector3(0,.12f,.05f);
            Transform barrel=Shape("Tubo del lanzamisiles",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.34f,.44f,.34f),steel,missileLauncher);
            barrel.localRotation=Quaternion.Euler(90,0,0);
            Transform collar=Shape("Aro del lanzamisiles",PrimitiveType.Cylinder,new Vector3(0,0,.31f),new Vector3(.39f,.07f,.39f),new Color(1,.48f,.08f),missileLauncher);
            collar.localRotation=Quaternion.Euler(90,0,0);
            Shape("Aleta del lanzamisiles",PrimitiveType.Cube,new Vector3(.18f,0,-.28f),new Vector3(.17f,.07f,.23f),new Color(.85f,.18f,.08f),missileLauncher);
            Shape("Aleta del lanzamisiles",PrimitiveType.Cube,new Vector3(-.18f,0,-.28f),new Vector3(.17f,.07f,.23f),new Color(.85f,.18f,.08f),missileLauncher);
            Shape("Luz de boca del lanzamisiles",PrimitiveType.Sphere,new Vector3(0,0,.48f),new Vector3(.2f,.2f,.12f),Color.yellow,missileLauncher);
            missileMuzzle=new GameObject("Boca del lanzamisiles").transform;
            missileMuzzle.SetParent(missileLauncher,false);
            missileMuzzle.localPosition=new Vector3(0,0,.56f);
            missileLauncher.gameObject.SetActive(false);
        }

        void CreateHealthHearts()
        {
            healthHearts.Clear();
            float[] positions={38,82,126,160};
            for(int i=0;i<positions.Length;i++)
            {
                Transform heart=new GameObject("Corazón de vida flotante").transform;
                heart.SetParent(transform,false);
                heart.position=new Vector3(i%2==0?-.6f:.6f,1.15f,positions[i]);
                SphereCollider trigger=heart.gameObject.AddComponent<SphereCollider>();
                trigger.isTrigger=true;
                trigger.radius=.55f;
                Color red=new Color(1,.08f,.2f);
                Transform bottom=Shape("Punta del corazón",PrimitiveType.Cube,new Vector3(0,-.08f,0),new Vector3(.38f,.38f,.18f),red,heart);
                bottom.localRotation=Quaternion.Euler(0,0,45);
                Shape("Lóbulo del corazón",PrimitiveType.Sphere,new Vector3(-.13f,.08f,0),new Vector3(.3f,.3f,.2f),red,heart);
                Shape("Lóbulo del corazón",PrimitiveType.Sphere,new Vector3(.13f,.08f,0),new Vector3(.3f,.3f,.2f),red,heart);
                healthHearts.Add(new HealthHeart {view=heart,trigger=trigger,home=heart.position,phase=i*1.7f});
            }
        }

        void ConfigureEnemyAudio()
        {
            foreach(Enemy enemy in enemies)
            {
                AudioSource source=enemy.view.GetComponent<AudioSource>();
                if(source==null) source=enemy.view.gameObject.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.loop=false;
                source.spatialBlend=.25f;
                source.rolloffMode=AudioRolloffMode.Linear;
                source.minDistance=3;
                source.maxDistance=36;
                source.dopplerLevel=0;
                source.volume=data.effectsVolume;
                enemy.soundSource=source;
                enemy.soundAt=gameTime+Random.Range(.4f,1.2f);
            }
        }

        void PlayEnemySound(Enemy enemy,AudioClip clip,float volume)
        {
            if(enemy.soundSource!=null) enemy.soundSource.PlayOneShot(clip,volume);
            else audioSource.PlayOneShot(clip,volume);
        }

        void CreateMissileVisual(Bolt bolt)
        {
            bolt.missileModel=new GameObject("Modelo del misil").transform;
            bolt.missileModel.SetParent(bolt.view,false);
            Transform body=Shape("Cuerpo del misil",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.22f,.4f,.22f),new Color(.72f,.78f,.84f),bolt.missileModel);
            body.localRotation=Quaternion.Euler(90,0,0);
            Shape("Punta del misil",PrimitiveType.Sphere,new Vector3(0,0,.38f),new Vector3(.2f,.2f,.22f),new Color(1,.25f,.04f),bolt.missileModel);
            Shape("Aleta del misil",PrimitiveType.Cube,new Vector3(.15f,0,-.27f),new Vector3(.15f,.07f,.25f),new Color(1,.42f,.04f),bolt.missileModel);
            Shape("Aleta del misil",PrimitiveType.Cube,new Vector3(-.15f,0,-.27f),new Vector3(.15f,.07f,.25f),new Color(1,.42f,.04f),bolt.missileModel);
            Shape("Aleta del misil",PrimitiveType.Cube,new Vector3(0,.15f,-.27f),new Vector3(.07f,.15f,.25f),new Color(1,.42f,.04f),bolt.missileModel);
            Shape("Aleta del misil",PrimitiveType.Cube,new Vector3(0,-.15f,-.27f),new Vector3(.07f,.15f,.25f),new Color(1,.42f,.04f),bolt.missileModel);
            Shape("Escape del misil",PrimitiveType.Sphere,new Vector3(0,0,-.42f),new Vector3(.14f,.14f,.3f),new Color(1,.35f,.02f),bolt.missileModel);
            if(missileTrailMaterial==null)
            {
                Shader glassShader=Resources.Load<Shader>("EcoStackGlass");
                if(glassShader==null) Debug.LogError("No se encontró el shader EcoStackGlass para la estela del misil.");
                else
                {
                    missileTrailMaterial=new Material(glassShader);
                    missileTrailMaterial.color=new Color(1,.32f,.03f,.72f);
                    materials.Add(missileTrailMaterial);
                }
            }
            bolt.missileTrail=bolt.view.gameObject.AddComponent<TrailRenderer>();
            bolt.missileTrail.time=.3f;
            bolt.missileTrail.widthMultiplier=.14f;
            bolt.missileTrail.minVertexDistance=.04f;
            if(missileTrailMaterial!=null) bolt.missileTrail.sharedMaterial=missileTrailMaterial;
            bolt.missileTrail.enabled=false;
        }

        void ShowMissileLauncher()
        {
            if(missileLauncher==null) return;
            foreach(Renderer renderer in standardGunRenderers)
                if(renderer!=null) renderer.enabled=false;
            missileLauncher.gameObject.SetActive(true);
            missileLauncherUntil=gameTime+.85f;
        }

        void UpdateWeaponVisuals()
        {
            if(missileLauncher==null || !missileLauncher.gameObject.activeSelf || gameTime<missileLauncherUntil) return;
            missileLauncher.gameObject.SetActive(false);
            foreach(Renderer renderer in standardGunRenderers)
                if(renderer!=null) renderer.enabled=true;
        }

        void StartCombat()
        {
            if(actorsPrepared) return;
            gun=new GameObject("Arma de energía").transform;
            gun.SetParent(player,false);
            gun.localPosition=new Vector3(.48f,1.18f,.22f);
            Shape("Carcasa arma",PrimitiveType.Cube,Vector3.zero,new Vector3(.27f,.3f,.7f),steel,gun);
            Shape("Empuñadura",PrimitiveType.Cube,new Vector3(0,-.2f,-.15f),new Vector3(.17f,.28f,.22f),Color.black,gun);
            Shape("Luz energía",PrimitiveType.Cube,new Vector3(0,.16f,0),new Vector3(.17f,.03f,.4f),Color.cyan,gun);
            muzzle=new GameObject("Boca del arma").transform;
            muzzle.SetParent(gun,false); muzzle.localPosition=Vector3.forward*.48f;

            foreach(Hazard h in hazards)
                if(h.kind<2) AddEnemy(h.view,h.home,h.kind);
            for(int i=0;i<4;i++)
            {
                Vector3 home=new Vector3(i%2==0?-9:9,.9f,42+i*30);
                Transform t=BuildHazardModel(0,home);
                t.name="Torreta centinela";
                Shape("Torreta cañón",PrimitiveType.Cube,new Vector3(0,.6f,-.6f),new Vector3(.35f,.35f,1.5f),steel,t);
                AddEnemy(t,home,2);
            }
            Vector3 bossHome=new Vector3(0,1.5f,164);
            Transform boss=BuildHazardModel(0,bossHome);
            boss.localScale=Vector3.one*3;
            boss.name="Jefe: Núcleo de seguridad";
            Shape("Luz núcleo",PrimitiveType.Sphere,new Vector3(0,.5f,0),Vector3.one*.6f,Color.red,boss);
            AddEnemy(boss,bossHome,3);
            for(int i=0;i<4;i++)
            {
                Transform kit=Shape("Botiquín",PrimitiveType.Cube,new Vector3(i%2==0?-8:8,.6f,32+i*36),new Vector3(.65f,.5f,.65f),Color.white,transform);
                Shape("Cruz médica",PrimitiveType.Cube,new Vector3(0,.27f,0),new Vector3(.4f,.04f,.12f),Color.red,kit);
                Shape("Cruz médica",PrimitiveType.Cube,new Vector3(0,.27f,0),new Vector3(.12f,.04f,.4f),Color.red,kit);
                medicalPickups.Add(kit);
            }
            aimPoint=player.position+Vector3.forward*20+Vector3.up;
            Notify("Misión: rescata 8 animales y destruye el Núcleo de seguridad. Clic: disparar.");
        }
        void AddEnemy(Transform view,Vector3 home,int kind)
        {
            int hp=kind==3?700:kind==2?130:kind==1?65:95;
            Transform indicator=Shape("Luz de ataque",PrimitiveType.Sphere,new Vector3(0,.8f,0),Vector3.one*.28f,Color.red,view);
            indicator.gameObject.SetActive(false);
            enemies.Add(new Enemy {view=view,home=home,kind=kind,health=hp,maximum=hp,attackAt=gameTime+1,warningLight=indicator});
        }

        void CombatInput()
        {
            bool fire=false, emp=false, reload=false, dash=false, shield=false, missile=false, one=false, two=false;
            Vector2 pointer=new Vector2(Screen.width*.5f,Screen.height*.5f);
#if ENABLE_INPUT_SYSTEM
            if(Mouse.current!=null)
            {
                pointer=Mouse.current.position.ReadValue();
                fire=Mouse.current.leftButton.isPressed;
                emp=Mouse.current.rightButton.wasPressedThisFrame;
            }
            if(Keyboard.current!=null)
            {
                reload=Keyboard.current[(Key)data.reloadBinding].wasPressedThisFrame;
                dash=Keyboard.current[(Key)data.dashBinding].wasPressedThisFrame;
                shield=Keyboard.current[(Key)data.shieldBinding].wasPressedThisFrame;
                missile=Keyboard.current[(Key)data.missileBinding].wasPressedThisFrame;
                one=Keyboard.current[(Key)data.weaponOneBinding].wasPressedThisFrame;
                two=Keyboard.current[(Key)data.weaponTwoBinding].wasPressedThisFrame;
                emp |= Keyboard.current[(Key)data.pulseBinding].wasPressedThisFrame;
            }
#else
            pointer=Input.mousePosition; fire=Input.GetMouseButton(0); emp=Input.GetMouseButtonDown(1);
            reload=Input.GetKeyDown((KeyCode)data.reloadBinding); dash=Input.GetKeyDown((KeyCode)data.dashBinding);
            shield=Input.GetKeyDown((KeyCode)data.shieldBinding); missile=Input.GetKeyDown((KeyCode)data.missileBinding);
            emp |= Input.GetKeyDown((KeyCode)data.pulseBinding);
            one=Input.GetKeyDown((KeyCode)data.weaponOneBinding); two=Input.GetKeyDown((KeyCode)data.weaponTwoBinding);
#endif
            if(one||two) { int choice=two?1:0; if(choice!=weapon) { weapon=choice; reloadAt=0; } }
            Ray ray=cameraTransform.GetComponent<Camera>().ScreenPointToRay(pointer);
            float distance;
            Plane plane=new Plane(Vector3.up,player.position+Vector3.up*1.2f);
            aimPoint=plane.Raycast(ray,out distance)?ray.GetPoint(Mathf.Min(distance,90)):player.position+body.forward*20+Vector3.up;
            // Aim assist only near the cursor; height is taken from the selected drone/robot.
            float best=60f;
            foreach(Enemy e in enemies)
            {
                if(e.dead) continue;
                Vector3 relative=e.view.position-ray.origin;
                float along=Vector3.Dot(relative,ray.direction);
                float error=Vector3.Distance(e.view.position,ray.GetPoint(along));
                if(along>0 && along<best && error<AimAssistTolerance(e.radius,data.aimAssist)) { best=along; aimPoint=e.view.position; }
            }
            gun.localScale=Vector3.Scale(gunBaseScale,new Vector3(1,1,weapon==0?1:1.55f));
            Vector3 gunDirection=aimPoint-gun.position;
            if(gunDirection.sqrMagnitude>.001f) gun.rotation=Quaternion.LookRotation(gunDirection);
            if(reloadAt>0 && gameTime>=reloadAt) { ammunition[weapon]=Magazine; reloadAt=0; }
            if(reload && ammunition[weapon]<Magazine && reloadAt==0) reloadAt=gameTime+1.4f;
            if(dash && gameTime>=nextDash) { dashUntil=gameTime+.28f; nextDash=gameTime+3; }
            if(InSanctuary) { queuedAbility=-1; return; }
            if(queuedAbility>=0)
            {
                int selected=queuedAbility;
                queuedAbility=-1;
                fire=false;
                UseAbilitySlot(selected,true);
            }
            if(shield) ActivateShield();
            if(missile) FireMissile();
            if(emp) ActivatePulse();
            if(fire && gameTime>=nextShot && reloadAt==0)
            {
                if(ammunition[weapon]==0) { reloadAt=gameTime+1.4f; return; }
                ammunition[weapon]--;
                nextShot=gameTime+(weapon==0?.32f:.11f);
                int damage=WeaponDamage(weapon,data.weaponLevel);
                Launch(muzzle.position,(aimPoint-muzzle.position).normalized*42,damage,false);
                Pulse(muzzle.position,Color.cyan,.24f);
                audioSource.PlayOneShot(shotSound,.7f);
                cameraShake=Mathf.Max(cameraShake,weapon==0?.16f:.08f);
            }
        }

        void FireMissile(bool useNearestTarget=false)
        {
            if(InSanctuary) { Notify("Las habilidades no se pueden usar en el santuario."); return; }
            if(gameTime<nextMissile) { Notify("El misil todavía se está recargando."); return; }
            Enemy target=null;
            float closestToAim=useNearestTarget?float.MaxValue:8f;
            float nearestDistance=float.MaxValue;
            foreach(Enemy enemy in enemies)
            {
                if(enemy.dead || !VisibleFrom(player.position+Vector3.up,enemy.view.position)) continue;
                if(useNearestTarget)
                {
                    float playerDistance=Vector3.Distance(player.position,enemy.view.position);
                    if(playerDistance<nearestDistance)
                    {
                        nearestDistance=playerDistance;
                        target=enemy;
                    }
                }
                else
                {
                    float aimDistance=Vector3.Distance(enemy.view.position,aimPoint);
                    if(aimDistance<closestToAim)
                    {
                        closestToAim=aimDistance;
                        target=enemy;
                    }
                }
            }
            if(target==null) { Notify("Apunta a un enemigo para lanzar el misil."); return; }
            if(energy<30) { Notify("Energía insuficiente para el misil (30)."); return; }
            energy-=30;
            nextMissile=gameTime+5;
            ShowMissileLauncher();
            Transform launchPoint=missileMuzzle!=null?missileMuzzle:muzzle;
            Vector3 direction=(target.view.position-launchPoint.position).normalized;
            Launch(launchPoint.position,direction*24,140,false,target,true);
            audioSource.PlayOneShot(missileSound,.35f);
            Notify("Lanzamisiles equipado: misil guiado lanzado.");
        }

        void ActivateShield()
        {
            if(InSanctuary) { Notify("Las habilidades no se pueden usar en el santuario."); return; }
            if(gameTime<nextShield) { Notify("El escudo todavía se está recargando."); return; }
            if(energy<20) { Notify("Energía insuficiente para el escudo (20)."); return; }
            energy-=20;
            shieldUntil=gameTime+5;
            nextShield=gameTime+10;
            if(shieldVisual!=null) shieldVisual.gameObject.SetActive(true);
            Pulse(player.position+Vector3.up,Color.cyan,2);
            audioSource.PlayOneShot(shieldSound,.85f);
            Notify("Escudo activo durante 5 segundos.");
        }

        void ActivatePulse()
        {
            if(InSanctuary) { Notify("Las habilidades no se pueden usar en el santuario."); return; }
            if(energy<40) { Notify("Energía insuficiente para el pulso EMP (40)."); return; }
            energy-=40;
            foreach(Enemy enemy in enemies)
                if(!enemy.dead && Vector3.Distance(enemy.view.position,player.position)<10 && VisibleFrom(player.position+Vector3.up,enemy.view.position))
                { enemy.stunUntil=gameTime+3; enemy.warning=false; enemy.warningLight.gameObject.SetActive(false); DamageEnemy(enemy,55); }
            Pulse(player.position+Vector3.up,Color.cyan,4);
            audioSource.PlayOneShot(blastSound,.35f);
            Notify("Pulso EMP activado.");
        }

        void UseAbilitySlot(int slot,bool fromHotbar=false)
        {
            if(slot==0) ActivateShield();
            else if(slot==1) FireMissile(fromHotbar);
            else if(slot==2) ActivatePulse();
        }

        void BeginRebind(int binding)
        {
            pendingRebind=binding;
            rebindMessage="Presiona una tecla. Escape cancela.";
        }

        void CaptureBinding()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard=Keyboard.current;
            if(keyboard==null) return;
            if(keyboard.escapeKey.wasPressedThisFrame) { pendingRebind=-1; rebindMessage=""; return; }
            foreach(var keyControl in keyboard.allKeys)
            {
                if(!keyControl.wasPressedThisFrame) continue;
                Key key=keyControl.keyCode;
                if(key==Key.None || key==Key.Escape) continue;
                SetCapturedBinding((int)key);
                return;
            }
#else
            if(Input.GetKeyDown(KeyCode.Escape)) { pendingRebind=-1; rebindMessage=""; return; }
            for(int key=(int)KeyCode.A;key<=(int)KeyCode.Z;key++)
                if(Input.GetKeyDown((KeyCode)key)) { SetCapturedBinding(key); return; }
            for(int key=(int)KeyCode.Alpha0;key<=(int)KeyCode.Alpha9;key++)
                if(Input.GetKeyDown((KeyCode)key)) { SetCapturedBinding(key); return; }
            foreach(KeyCode key in LegacySpecialBindings)
                if(Input.GetKeyDown(key)) { SetCapturedBinding((int)key); return; }
#endif
        }

        void SetCapturedBinding(int key)
        {
            for(int i=0;i<12;i++)
                if(i!=pendingRebind && GetBinding(i)==key)
                {
                    rebindMessage="Esa tecla ya está asignada. Prueba otra.";
                    return;
                }
            SetBinding(pendingRebind,key);
            pendingRebind=-1;
            rebindMessage="";
            Save();
            Notify("Control actualizado.");
        }

        int GetBinding(int index)
        {
            switch(index)
            {
                case 0: return data.forwardBinding;
                case 1: return data.backBinding;
                case 2: return data.leftBinding;
                case 3: return data.rightBinding;
                case 4: return data.jumpBinding;
                case 5: return data.reloadBinding;
                case 6: return data.dashBinding;
                case 7: return data.pulseBinding;
                case 8: return data.weaponOneBinding;
                case 9: return data.weaponTwoBinding;
                case 10: return data.shieldBinding;
                default: return data.missileBinding;
            }
        }

        void SetBinding(int index,int key)
        {
            switch(index)
            {
                case 0: data.forwardBinding=key; break;
                case 1: data.backBinding=key; break;
                case 2: data.leftBinding=key; break;
                case 3: data.rightBinding=key; break;
                case 4: data.jumpBinding=key; break;
                case 5: data.reloadBinding=key; break;
                case 6: data.dashBinding=key; break;
                case 7: data.pulseBinding=key; break;
                case 8: data.weaponOneBinding=key; break;
                case 9: data.weaponTwoBinding=key; break;
                case 10: data.shieldBinding=key; break;
                default: data.missileBinding=key; break;
            }
        }

        bool VisibleFrom(Vector3 origin,Vector3 target)
        {
            Vector3 d=target-origin;
            int hitCount=Physics.RaycastNonAlloc(origin,d.normalized,raycastHits,d.magnitude,~0,QueryTriggerInteraction.Ignore);
            if(hitCount==raycastHits.Length)
            {
                foreach(RaycastHit hit in Physics.RaycastAll(origin,d.normalized,d.magnitude,~0,QueryTriggerInteraction.Ignore))
                    if(IsWorldObstruction(hit)) return false;
                return true;
            }
            for(int i=0;i<hitCount;i++)
                if(IsWorldObstruction(raycastHits[i])) return false;
            return true;
        }
        bool IsWorldObstruction(RaycastHit hit)
        {
            return hit.transform!=player && !hit.transform.IsChildOf(player);
        }
        void MoveEnemy(Enemy e,Vector3 destination,float speed,float dt)
        {
            Vector3 offset=destination-e.view.position; offset.y=0;
            float step=Mathf.Min(speed*dt,offset.magnitude);
            if(step<.001f) return;
            Vector3 direction=offset.normalized;
            float radius=e.kind==3?1.5f:.55f;
            // Keep solid cover between the pursuer and player; try side-stepping when blocked.
            if(!Physics.SphereCast(e.view.position,radius,direction,out RaycastHit hit,step+.15f,~0,QueryTriggerInteraction.Ignore))
                e.view.position+=direction*step;
            else
            {
                Vector3 side=Vector3.Cross(Vector3.up,direction);
                if(!Physics.SphereCast(e.view.position,radius,side,out hit,step+.15f,~0,QueryTriggerInteraction.Ignore)) e.view.position+=side*step;
            }
            Vector3 p=e.view.position; p.x=Mathf.Clamp(p.x,-11,11); p.z=Mathf.Clamp(p.z,12,177); e.view.position=p;
        }
        void TickCombat(float dt)
        {
            energy=Mathf.Min(100,energy+10*dt);
            UpdateWeaponVisuals();
            if(shieldVisual!=null)
            {
                bool shieldActive=gameTime<shieldUntil && !defeated;
                if(shieldVisual.gameObject.activeSelf!=shieldActive) shieldVisual.gameObject.SetActive(shieldActive);
                if(shieldActive)
                {
                    float pulse=1+Mathf.Sin(gameTime*8)*.035f;
                    shieldVisual.localScale=new Vector3(2.2f,2.4f,2.2f)*pulse;
                }
            }
            damageFlash=Mathf.Lerp(damageFlash,0,8*dt);
            hitFlash=Mathf.Lerp(hitFlash,0,10*dt);
            if(InSanctuary)
            {
                if(!checkpoint) { checkpoint=true; Notify("Punto de control activado. Aquí recuperas vida y puedes comprar mejoras."); }
                health=Mathf.Min(100,health+18*dt);
            }
            foreach(Transform kit in medicalPickups)
                if(kit.gameObject.activeSelf && health<100 && Vector3.Distance(player.position+Vector3.up*.6f,kit.position)<1.4f)
                { health=Mathf.Min(100,health+35); kit.gameObject.SetActive(false); Notify("Botiquín: +35 de vida."); }
            foreach(HealthHeart heart in healthHearts)
            {
                if(!heart.view.gameObject.activeSelf) continue;
                heart.view.position=heart.home+Vector3.up*Mathf.Sin(gameTime*2.7f+heart.phase)*.18f;
                heart.view.Rotate(0,55*dt,0,Space.World);
                float contactDistance=controller.radius+heart.trigger.radius;
                if(Vector3.Distance(controller.bounds.center,heart.view.position)<=contactDistance)
                {
                    int recovered=Mathf.Min(25,100-Mathf.RoundToInt(health));
                    health+=recovered;
                    heart.view.gameObject.SetActive(false);
                    Pulse(heart.view.position,Color.red,.7f);
                    audioSource.PlayOneShot(pickupSound,.3f);
                    Notify(recovered>0?"Corazón recogido: +"+recovered+" de vida.":"Corazón recogido; vida al máximo.");
                }
            }
            foreach(Enemy e in enemies)
            {
                if(e.dead) continue;
                if(e.stunUntil>gameTime) continue;
                float range=Vector3.Distance(player.position,e.view.position);
                if(range<24 && gameTime>=e.soundAt)
                {
                    PlayEnemySound(e,e.kind==1?droneSound:robotSound,1f);
                    e.soundAt=gameTime+Random.Range(2.2f,3.8f);
                }
                if(InSanctuary)
                {
                    e.warning=false; e.warningLight.gameObject.SetActive(false);
                    if(e.kind<2) MoveEnemy(e,e.home,2,dt);
                    continue;
                }
                Vector3 target=player.position+Vector3.up;
                Vector3 facing=target-e.view.position; facing.y=0;
                if(facing.sqrMagnitude>.001f) e.view.rotation=Quaternion.LookRotation(-facing);
                bool canSee=range<22 && VisibleFrom(e.view.position+Vector3.up,player.position+Vector3.up);
                if(canSee) { e.lastSeen=player.position; e.alertUntil=gameTime+5; }
                bool alert=e.alertUntil>gameTime;
                if(!alert)
                {
                    if(e.kind<2)
                    {
                        if(gameTime>=e.patrolUntil)
                        {
                            e.patrolSide=-e.patrolSide;
                            if(e.patrolSide==0) e.patrolSide=1;
                            e.patrolUntil=gameTime+4;
                        }
                        Vector3 patrol=e.home+new Vector3(e.patrolSide*4.5f,0,Mathf.Sin(gameTime*.35f+e.home.z)*2);
                        MoveEnemy(e,patrol,1.4f,dt);
                    }
                    continue;
                }
                if(e.kind==0 && range>1.25f) MoveEnemy(e,e.lastSeen,2.8f,dt);
                if(e.kind==1)
                {
                    if(range>10) MoveEnemy(e,e.lastSeen,3.2f,dt);
                    Vector3 p=e.view.position; p.y=e.home.y+Mathf.Sin(gameTime*2+e.home.z)*.35f; e.view.position=p;
                }
                if(e.kind==3 && range>9) MoveEnemy(e,e.lastSeen,1.5f,dt);
                if(range<(e.kind==3?3.1f:1.7f) && e.kind!=1) TakeDamage(e.kind==3?30:18,"Golpe de robot");
                float attackRange=e.kind==0?8:25;
                if(range<attackRange && gameTime>=e.attackAt && !e.warning && VisibleFrom(e.view.position,target))
                {
                    e.warning=true; e.target=target; e.fireAt=gameTime+(e.kind==3?.9f:.7f);
                    e.warningLight.gameObject.SetActive(true);
                    PlayEnemySound(e,e.kind==1?droneSound:robotSound,.9f);
                }
                if(e.warning && gameTime>=e.fireAt)
                {
                    e.warning=false; e.warningLight.gameObject.SetActive(false);
                    e.attackAt=gameTime+(e.kind==3 && e.health<e.maximum/2?1.1f:2.2f);
                    PlayEnemySound(e,e.kind==1?droneShotSound:robotShotSound,1f);
                    Vector3 direction=(e.target-e.view.position).normalized;
                    int spread=e.kind==3?1:0;
                    for(int n=-spread;n<=spread;n++)
                        Launch(e.view.position+direction*(e.kind==3?2:.8f),Quaternion.Euler(0,n*13,0)*direction*(e.kind==3?13:10),e.kind==3?25:14,true);
                }
            }
            UpdateBolts(dt);
            for(int i=flashes.Count-1;i>=0;i--)
            {
                flashes[i].view.localScale*=1+dt*3;
                if(gameTime>=flashes[i].expires)
                {
                    Flash flash=flashes[i];
                    flashes.RemoveAt(i);
                    RecycleFlash(flash);
                }
            }
            if(!defeated && !missionAwarded && bossDefeated && sessionRescues>=8 && InSanctuary)
            {
                missionAwarded=true; victoryScreen=true;
                if(!data.missionCompleted) { data.coins+=250; data.missionCompleted=true; }
                Save();
            }
        }
        void Launch(Vector3 origin,Vector3 velocity,int damage,bool hostile,Enemy target=null,bool missile=false)
        {
            Color color=hostile?new Color(1,.2f,.05f):missile?new Color(1,.55f,.08f):Color.cyan;
            string name=hostile?"Luz proyectil enemigo":missile?"Misil guiado":"Luz pulso del jugador";
            Bolt bolt=boltPool.Count>0?boltPool.Pop():new Bolt
            {
                view=Shape(name,PrimitiveType.Sphere,origin,new Vector3(.17f,.17f,.45f),color,transform)
            };
            Transform view=bolt.view;
            view.name=name;
            view.GetComponent<Renderer>().sharedMaterial=SurfaceFor(name,color);
            if(missile && bolt.missileModel==null) CreateMissileVisual(bolt);
            view.GetComponent<Renderer>().enabled=!missile;
            if(bolt.missileModel!=null) bolt.missileModel.gameObject.SetActive(missile);
            if(bolt.missileTrail!=null)
            {
                bolt.missileTrail.Clear();
                bolt.missileTrail.enabled=missile;
            }
            view.localScale=missile?Vector3.one:new Vector3(.17f,.17f,.45f);
            view.position=origin;
            view.rotation=Quaternion.LookRotation(velocity);
            view.gameObject.SetActive(true);
            bolt.velocity=velocity;
            bolt.damage=damage;
            bolt.hostile=hostile;
            bolt.missile=missile;
            bolt.target=target;
            bolt.expires=gameTime+4;
            bolts.Add(bolt);
        }
        void RecycleBolt(Bolt bolt)
        {
            bolt.view.gameObject.SetActive(false);
            if(bolt.missileTrail!=null)
            {
                bolt.missileTrail.Clear();
                bolt.missileTrail.enabled=false;
            }
            bolt.target=null;
            boltPool.Push(bolt);
        }
        // Segment/sphere intersection prevents fast projectiles skipping small targets.
        public static float SegmentHit(Vector3 start,Vector3 end,Vector3 center,float radius)
        {
            Vector3 d=end-start, m=start-center;
            float a=Vector3.Dot(d,d), c=Vector3.Dot(m,m)-radius*radius;
            if(c<=0) return 0;
            if(a<.000001f) return -1;
            float b=Vector3.Dot(m,d), discriminant=b*b-a*c;
            if(discriminant<0) return -1;
            float t=(-b-Mathf.Sqrt(discriminant))/a;
            return t>=0 && t<=1?t:-1;
        }
        void UpdateBolts(float dt)
        {
            for(int i=bolts.Count-1;i>=0;i--)
            {
                Bolt b=bolts[i];
                if(b.missile && b.target!=null && !b.target.dead)
                    b.velocity=(b.target.view.position-b.view.position).normalized*24;
                Vector3 a=b.view.position, end=a+b.velocity*dt;
                float length=Vector3.Distance(a,end), first=2; Enemy victim=null; bool playerHit=false;
                if(gameTime>=b.expires) { bolts.RemoveAt(i); RecycleBolt(b); continue; }
                first=ClosestWorldHitFraction(a,b.velocity.normalized,length);
                if(b.hostile && !InSanctuary && !defeated)
                {
                    float t=SegmentHit(a,end,player.position+Vector3.up*.9f,.6f);
                    if(t>=0 && t<first) { first=t; playerHit=true; }
                }
                else if(!b.hostile)
                {
                    foreach(Enemy e in enemies)
                    {
                        if(e.dead) continue;
                        float t=SegmentHit(a,end,e.view.position,e.radius);
                        if(t>=0 && t<first) { first=t; victim=e; }
                    }
                }
                if(first<=1)
                {
                    if(playerHit) TakeDamage(b.damage,"Proyectil enemigo");
                    Vector3 impact=Vector3.Lerp(a,end,first);
                    if(b.missile)
                    {
                        foreach(Enemy enemy in enemies)
                            if(!enemy.dead && Vector3.Distance(enemy.view.position,impact)<5)
                                DamageEnemy(enemy,enemy==victim?b.damage:70);
                    }
                    else if(victim!=null) DamageEnemy(victim,b.damage);
                    Pulse(impact,b.hostile?Color.yellow:b.missile?new Color(1,.55f,.08f):Color.cyan,b.missile?1.2f:.25f);
                    bolts.RemoveAt(i); RecycleBolt(b);
                }
                else b.view.position=end;
            }
        }
        float ClosestWorldHitFraction(Vector3 origin,Vector3 direction,float length)
        {
            int hitCount=Physics.RaycastNonAlloc(origin,direction,raycastHits,length,~0,QueryTriggerInteraction.Ignore);
            float closest=2;
            if(hitCount==raycastHits.Length)
            {
                foreach(RaycastHit hit in Physics.RaycastAll(origin,direction,length,~0,QueryTriggerInteraction.Ignore))
                    if(IsWorldObstruction(hit)) closest=Mathf.Min(closest,hit.distance/Mathf.Max(length,.0001f));
                return closest;
            }
            for(int i=0;i<hitCount;i++)
                if(IsWorldObstruction(raycastHits[i]))
                    closest=Mathf.Min(closest,raycastHits[i].distance/Mathf.Max(length,.0001f));
            return closest;
        }
        void DamageEnemy(Enemy e,int amount)
        {
            if(e.dead) return;
            e.health=Mathf.Max(0,e.health-amount);
            hitFlash=.75f;
            cameraShake=Mathf.Max(cameraShake,.12f);
            if(e.health>0) return;
            e.dead=true; e.view.gameObject.SetActive(false); destroyed++;
            data.coins+=e.kind==3?100:12;
            Pulse(e.view.position,new Color(1,.45f,.1f),e.kind==3?2:.8f);
            if(e.kind==3) { bossDefeated=true; foreach(Enemy other in enemies) if(other.kind==3 && !other.dead) bossDefeated=false; Notify("Núcleo destruido. Rescata 8 animales y regresa al santuario para completar la misión."); }
            Save();
        }
        void Pulse(Vector3 position,Color color,float size)
        {
            if(flashes.Count>=40) return;
            Flash flash=flashPool.Count>0?flashPool.Pop():new Flash
            {
                view=Shape("Luz impacto",PrimitiveType.Sphere,position,Vector3.one*size,color,transform)
            };
            Transform view=flash.view;
            view.GetComponent<Renderer>().sharedMaterial=SurfaceFor("Luz impacto",color);
            view.position=position;
            view.localScale=Vector3.one*size;
            view.gameObject.SetActive(true);
            flash.expires=gameTime+.16f;
            flashes.Add(flash);
        }
        void RecycleFlash(Flash flash)
        {
            flash.view.gameObject.SetActive(false);
            flashPool.Push(flash);
        }
        void TakeDamage(int amount,string cause)
        {
            if(defeated || InSanctuary || gameTime<damageUntil || gameTime<dashUntil) return;
            damageUntil=gameTime+.85f;
            if(gameTime<shieldUntil)
            {
                cameraShake=.12f;
                audioSource.PlayOneShot(shieldSound,.5f);
                Pulse(player.position+Vector3.up,Color.cyan,.7f);
                return;
            }
            damageFlash=1;
            cameraShake=.28f;
            audioSource.PlayOneShot(hitSound,.2f);
            if(data.shields>0) { data.shields--; Notify("Escudo consumido: impacto bloqueado."); Save(); return; }
            amount=Mathf.RoundToInt(amount*(difficulty==0?.65f:difficulty==2?1.35f:1));
            health=Mathf.Max(0,health-amount);
            ScatterAnimals();
            Notify(cause+": -"+amount+" de vida. Recupera los animales caídos.");
            if(health<=0)
            {
                defeated=true; defeatCause=cause; data.coins=Mathf.Max(0,data.coins-10); Save();
                PlayDefeatMusic();
            }
        }
        void RetryCombat()
        {
            ScatterAnimals(); ResetCombat(false);
            controller.enabled=false;
            player.position=checkpoint?sanctuaryRespawn:playerStart;
            controller.enabled=true; verticalSpeed=0;
            PlayBackgroundMusic();
            Notify("Reintento: animales rescatados y mejoras conservados. Enemigos reiniciados.");
        }
        void ResetCombat(bool fresh)
        {
            health=100; energy=100; ammunition[0]=12; ammunition[1]=24;
            defeated=false; victoryScreen=false; paused=false; reloadAt=0; nextShot=0; nextDash=0; dashUntil=0;
            shieldUntil=0; nextShield=0; nextMissile=0;
            missileLauncherUntil=0;
            if(shieldVisual!=null) shieldVisual.gameObject.SetActive(false);
            if(missileLauncher!=null)
            {
                missileLauncher.gameObject.SetActive(false);
                foreach(Renderer renderer in standardGunRenderers)
                    if(renderer!=null) renderer.enabled=true;
            }
            damageUntil=gameTime+2; bossDefeated=false; missionAwarded=false;
            foreach(Bolt b in bolts) RecycleBolt(b); bolts.Clear();
            foreach(Flash f in flashes) RecycleFlash(f); flashes.Clear();
            foreach(Enemy e in enemies)
            { e.health=e.maximum; e.dead=false; e.warning=false; e.stunUntil=0; e.attackAt=gameTime+2; e.soundAt=gameTime+Random.Range(.2f,1f); e.view.position=e.home; e.view.gameObject.SetActive(true); e.warningLight.gameObject.SetActive(false); }
            foreach(Transform kit in medicalPickups) kit.gameObject.SetActive(true);
            foreach(HealthHeart heart in healthHearts) heart.view.gameObject.SetActive(true);
            queuedAbility=-1;
            if(fresh) { sessionRescues=0; destroyed=0; checkpoint=false; briefing=true; }
        }
    }
}
