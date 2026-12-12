# Essai autonome de groupe — 28 septembre 2026

Demande : voir des personnages simulés qui bougent et parlent, sans contrôle nécessaire.

Référence : `docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5,8. Les stations restent fixes ; les mouvements sont corporels et les petits pas servent aux rotations. Aucun déplacement libre, vote, rôle ou canal privé n’est ajouté. Les voix sont une adaptation de démonstration hors ligne, pas des messages de joueurs ni des décisions d’IA.

## Fonctionnement

- Six exemplaires du personnage actuel, bouche v04 intégrée.
- Six répliques françaises originales, synthétisées localement avec les voix macOS Thomas, Jacques et Amélie déjà installées. Aucun service distant, abonnement ou dépense.
- Un interlocuteur à la fois, ouverture buccale pilotée par l’énergie de sa voix ; fermeture pendant les pauses. Les autres restent silencieux.
- Regards vers celui qui parle, rotations avec les petits pas existants, respiration et gestes pointer/oui/non.
- Caméra automatique alternant vue du groupe et plans de conversation.
- Boucle de 33 secondes ; Échap quitte l’application. Aucun micro, compte, salon ou réseau requis.

Il s’agit d’une conversation scénarisée, avec variations de regard, et non d’agents capables de jouer une vraie partie. Les apparences sont identiques à ce stade ; ce ne sont pas six nouveaux personnages artistiques.

## Isolation

`SocialCrowdDemo` n’est activé que dans un build portant `WEREWOLF_SOCIAL_DEMO`. `tools/unity/build.py --target macos --social-demo` crée ce paquet distinct ; les builds ordinaires n’activent pas ce comportement. La scène utilise `WEREWOLF_STANDING_DEMO` pour rester hors des salons multijoueurs. Les matériaux, règles et interfaces du jeu normal ne sont pas modifiés.

## Livrables et contrôle

- Code : `Unity/Assets/Scripts/Runtime/SocialCrowdDemo.cs`.
- Audio source : `Unity/Assets/Resources/SocialDemoVoices/voice-0.wav` à `voice-5.wav` ; mono PCM16, 16 kHz, durées contrôlées entre 2,89 et 4,08 secondes.
- Build Mac arm64 : `artifacts/builds/20260928T210819Z-84997723/macos`, compilation et signature vérifiées.
- ZIP : `artifacts/release/social-crowd-v01-mac/Demo-six-personnages-Mac.zip`.
- Capture reproductible : `tools/unity/film_social_crowd.py`.
- Vidéo et journal : `artifacts/art/social-crowd-v01/player/`.

Le démarrage a nécessité d’activer `Application.runInBackground` dès l’installation du composant, avant les attentes de premières images. Les candidats précédents et leurs diagnostics sont conservés ; ils ne constituent pas la livraison finale.

Revue visuelle : six avatars autour du foyer, changement de cadrage, rotation des regards et bouche ouverte/fermée examinés dans les captures Player. Le journal `CROWD_SPEECH` relève les six ouvertures et la liaison des blendshapes. La vidéo utilise la même chronologie vocale, remontée à partir des fichiers originaux ; elle ne démontre pas une conversation réseau ou des microphones humains. L’audio de l’application est joué par des AudioSource locaux, partiellement spatialisés.

Contrôle final : 792 images, vidéo H.264/AAC 1280×720 de 33 secondes, marqueur de fin présent et aucune exception dans le journal. Aux échantillons relevés chaque seconde, les six avatars ont une ouverture non nulle et au plus un avatar dépasse 5 % à la fois. L’avatar 3 n’atteint que 12 % dans ces échantillons espacés ; ce relevé ne mesure pas les pics entre syllabes. Détails dans `player/review.json`. Aucun contrôle automatisé ne vaut validation esthétique du créateur.
