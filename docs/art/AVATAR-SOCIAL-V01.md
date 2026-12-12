# Parole et gestes — première version, 28 septembre 2026

## Demande et références

Le créateur autorise l'ajout d'une bouche animée pendant la parole réelle et de gestes volontaires. Référence permanente : `docs/REFERENCE-LOUPGAROU.md`, « Décisions exprimées » ; `docs/reference-plugin/04-visibilite-chats-et-interactions.md`, §§1–2 (visibilité distincte de la communication), §5 (place logique fixe, regard, clic de vote), §6 (mort/déconnexion), §8 (indices sonores privés). La voix et les gestes sont des adaptations Unity demandées, pas des fonctions déduites du plugin.

À préserver : aucune animation ne réveille un observateur endormi, aucun paquet de geste ne vote ni n'active un pouvoir, aucun changement de rôle ou canal privé. Le vocal reste celui de `.planning/PROJECT.md` : commun entre vivants, droits des morts séparés, aucune nouvelle voix privée des loups.

## Réalisation

- Les avatars du salon et de la partie utilisent désormais le personnage debout et ses quatre animations de pas corrigées v03. Caméra à 1,63 m, bancs masqués, ancrages logiques inchangés. Le regard distant pilote `StandingMotion`.
- `VoiceController.SpeechLevel` mesure les blocs capturés acceptés pour l'envoi ; `VoicePlayback.SpeechLevel(id)` mesure les échantillons effectivement consommés par la lecture audio. Aucune transmission supplémentaire d'indicateurs de parole.
- Enveloppe d'énergie avec seuil de bruit, attaque courte, retour au repos. Silence, micro coupé, révocation, son coupé ou avatar masqué : fermeture. Ce n'est pas une reconnaissance de phonèmes ; un bruit suffisamment fort peut aussi produire du mouvement.
- `MouthOpen` déforme discrètement lèvre inférieure/menton du maillage fourni. Le modèle initial n'a pas de cavité buccale ni de mâchoire indépendante. Le premier essai de cavité a été rejeté en contrôle interne ; la version conservée préserve le visage et ne prétend pas simuler toutes les formes de parole.
- **P** : pointer dans la direction regardée ; **Y** : acquiescer ; **N** : secouer la tête. Touches actives uniquement dans la vue de jeu, hors saisie de texte/menu. Aucun clic n'est détourné.
- Gestes brefs avec entrée/sortie progressive, superposés au mouvement debout. Le pointage anime le bras droit et replie les autres doigts ; le cou accompagne oui/non. Les pieds et la station restent sous le contrôle de `StandingMotion`.
- Serveur : format borné, auteur authentifié, séquence, époque, filtrage par destinataire et délai de 1,5 s. Protocole 13 : les participants doivent utiliser la même nouvelle version. Le client joue immédiatement son geste admis localement ; l'hôte reste autoritaire pour sa diffusion.
- Les gestes suivent les permissions de regard existantes, y compris leur fermeture en fin de partie. Pas d'ajout silencieux d'une permission de rôle.

## Sources

`art/blender/speaking-character-v01/character-speaking-v01.blend`, `tools/blender/build_speaking_character.py` ; export Unity du seul IdleStanding, les quatre FBX de pas et leur contrat v03 sont conservés. Le personnage provient du GLB fourni par le créateur.

## Vérification et limites

Vérifications Unity locales : 2 tests de déformation/retour au repos, 2 tests de capture/lecture audio (microphone simulé), 2 tests réseau des gestes, 5 tests du regard dont anti-rejeu, 2 tests des places/caméra, 6 tests debout dont absence de rollback et 2 tests votes/Capitaine. Les tests de format des gestes (1) et d’enveloppe vocale (2) passent également.

Résultats : `artifacts/tests/social-integration-v01/results.xml` (16/17 au premier passage ; un test gaze conservait une ancienne valeur attendue après adaptation, corrigé et rejoué 5/5 dans `20260928T131843Z-53800ed3`) ; `20260928T131439Z-a0c99fdd` (expression 2/2), `20260928T132017Z-0339f207` (voix 2/2), `20260928T130105Z-4453cc39` (enveloppe 2/2), `20260928T132237Z-4cb53f82` (format 1/1). Les échecs intermédiaires sont conservés : listener absent dans le test, mauvais périphérique simulé et redémarrage de capture dans le même tick au changement d’époque. Ce dernier point est corrigé dans le runtime. La démonstration visuelle emploie une voix française synthétique enregistrée et des gestes scénarisés ; elle ne vaut pas essai humain de microphone ni recette Internet/Windows. L'avis esthétique reste celui du créateur.


## Livraison locale

Build Mac arm64 `artifacts/builds/20260928T132417Z-39cd4c5e/macos`, archive `artifacts/release/avatar-social-v01-mac/Loup-Garou-parole-gestes-Mac.zip`. Manifeste complémentaire des nouvelles sources (y compris fichiers non indexés) à côté du ZIP. Vidéo réelle Player de 24 s avec piste de voix synthétique : `artifacts/art/avatar-social-v01/reviewed/personnage-parole-gestes.mp4`. Les captures de bouche, pointage et posture ont été inspectées. Après correction des axes de flexion propres à chaque doigt, tests expression rejoués 2/2 : `artifacts/tests/20260928T132521Z-4305ecfe/results.xml`.

La vidéo montre la mâchoire en gros plan (début), puis pointer à 12 s, oui à 15 s, non à 18 s et un second pointage à 21 s. Les deux premiers enregistrements restent des essais internes ; utiliser `reviewed/`. Le premier avait une piste synthétique vide, désormais refusée par le script de capture ; le deuxième a servi à corriger la flexion des doigts.
