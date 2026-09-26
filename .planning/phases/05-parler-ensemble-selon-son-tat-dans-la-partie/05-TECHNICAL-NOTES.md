# Notes ciblées pour le plan vocal

Consultation primaire du26septembre2026, avant plan technique. Rien n’est installé ni capturé.

## Permission macOS — ne pas supposer l’API iOS suffisante

La [page Unity6000.3 RequestUserAuthorization](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Application.RequestUserAuthorization.html) décrit iOS et WebGL, pas une garantie de détection du refus sur macOS. Compiler l’appel et obtenir `true` ne prouve donc pas la permission Mac. [Apple](https://developer.apple.com/documentation/bundleresources/requesting-authorization-for-media-capture-on-macos) exige le consentement par application et `NSMicrophoneUsageDescription` ; AVFoundation fournit statut et demande d’accès. Choix technique à vérifier : petit pont natif original AVFoundation compilé pour le Mac ciblé si Unity ne permet pas de distinguer les états ; pas de paquet/service externe. Consulter statut avant capture, demander seulement au geste, refuser proprement sans réinitialiser les autorisations OS. Conserver source/build reproductible du pont si retenu. [Réglages Player macOS](https://docs.unity3d.com/6000.3/Documentation/Manual/PlayerSettings-macOS.html).

Correction de revue05-04 : le dialogue de consentement appartient au temps humain. Il reste `Pending` sans timeout artificiel de 2 s et sans bloquer le jeu jusqu'à la réponse AVFoundation ou `CancelPending()` explicite à la fermeture/au changement de session. Le seuil de 2 s envisagé concerne uniquement l'attente de démarrage de capture (`Microphone.GetPosition`) en05-05. Le Player Mac produit par Unity est déjà signé ; toute modification ultérieure d'`Info.plist` doit être suivie d'une nouvelle signature ad hoc avant archive et d'un contrôle `codesign --verify --deep --strict`. Aucune de ces vérifications ne demande le microphone.

## Capture et lecture

[GetDeviceCaps](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Microphone.GetDeviceCaps.html) : min/max0 signifient support de toute fréquence ; vérifier le taux et canaux effectivement obtenus. [AudioClip.GetData](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AudioClip.GetData.html) utilise un offset en frames, pas multiplié par le nombre de canaux. Buffer circulaire : traiter son rebouclage, convertir vers mono et conserver phase de rééchantillonnage entre blocs. Le traitement Unity reste sur son thread approprié ; le callback audio consomme un tampon sûr et ne fait ni réseau ni appels scène.

## ADPCM — spécifier exactement le format

[RFC3551 §4.5.1](https://www.rfc-editor.org/rfc/rfc3551.html#section-4.5.1) distingue IMA-WAV et DVI4 : premier échantillon versus prédicteur dans en-tête, nombre impair versus pair d’échantillons, ordre des demi-octets opposé. Ne pas mélanger les deux sous le nom générique IMA. Fixer endian, taille, état initial, saturation et nombre d’échantillons. Une option compatible IMA-WAV mono est321échantillons (≈20ms à16kHz), en-tête4octets et160octets de codes ; proposition arithmétique à éprouver, pas choix déjà livré. Le binaire FFmpeg installé peut servir d’oracle externe par fichiers WAV synthétiques, sans reprendre son code dans le jeu. Un aller-retour encoder/décoder écrits ensemble ne suffit pas comme seule preuve.

## Limites de preuve

Le test synthétique doit traverser codec, vraies connexions TLS, routeur et tampon/AudioSource Unity, avec droits vérifiés sur les octets. Il ne prouve pas que deux humains ont parlé au micro ni évalué la qualité acoustique. Ne pas activer le microphone ambiant pendant cette session autonome pour fabriquer cette preuve. Faire les builds et tests indépendants, garder la recette humaine explicite.

## Préflight local du 26 septembre

`xcrun --find clang` et `xcrun --show-sdk-path` trouvent les CommandLineTools et le SDK macOS installés ; aucune installation n’est nécessaire pour éprouver le petit pont. Le header primaire local `MacOSX.sdk/System/Library/Frameworks/AVFoundation.framework/Headers/AVCaptureDevice.h`, lignes 1994–2055, expose les quatre états NotDetermined=0, Restricted=1, Denied=2, Authorized=3 ainsi que les deux méthodes de statut et demande (macOS 10.14+). Son commentaire précise que le callback arrive sur une queue arbitraire : transférer seulement l’état de façon sûre, puis traiter toute capture/UI sur le thread Unity. Créer un AVCaptureDeviceInput avant le geste serait aussi susceptible de déclencher le dialogue automatiquement ; ne pas le faire au démarrage.

FFmpeg installé expose `adpcm_ima_wav` dans ses encodeurs. Ces vérifications attestent la présence des outils et déclarations, sans compilation d’un pont, demande de permission ni capture audio à ce stade.

### Préflight du format IMA-WAV (signal artificiel uniquement)

L’encodeur FFmpeg installé refuse `-block_size 164` avec « block size must be power of 2 », bien que son option accepte numériquement 32…8192. Un bloc 256 est accepté. En revanche, son **décodeur** accepte un WAV IMA mono construit avec un bloc de 164 octets et produit exactement les 321 échantillons déclarés : `artifacts/voice-preflight/result.json`, `ima164-synthetic.wav` et `ima164-decoded.s16`. Le payload utilise une suite artificielle de nibbles, sans microphone ; ce test valide le conteneur et l’oracle de décodage, pas un codec C# ni la qualité de voix.

Le futur plan peut donc conserver les trames de 321 échantillons et valider leur encodeur C# par décodage FFmpeg, puis valider le décodeur C# à partir de blocs FFmpeg de taille compatible (ou de vecteurs figés). Sinon, adopter un bloc de puissance de deux avec durée explicitement calculée. Ne pas bloquer le développement sur l’hypothèse fausse que l’encodeur FFmpeg peut produire directement 164 octets ; conserver les tests croisés indépendants dans les deux sens.

### Oracle de décodage préparé

Le générateur suivi `tools/unity/voice_codec_oracle.py` (commit `d5912ae`) produit trois cas purement synthétiques avec FFmpeg : silence, impulsions aux limites et tons. Voir `05-CODEC-ORACLE.md` pour les 505 échantillons par bloc de 256 octets, les commandes et empreintes. Ces fixtures fournissent un oracle indépendant au futur décodeur C# ; elles ne valident aucun code vocal Unity. Le test inverse encodeur C# 321 échantillons → FFmpeg reste à réaliser pendant la phase 5. Aucun microphone n'a été activé.

## Reconfirmation Windows avant planification — 26 septembre 2026

Référence de fonctionnement relue : `docs/REFERENCE-LOUPGAROU.md` et chapitre04 §§8,10. La voix est un ajout Unity ; aucune capture ambiante ni indice sonore d’action secrète ne doit être introduit par la vérification.

La documentation primaire [Unity6000.3 Microphone.Start](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Microphone.Start.html), consultée ce jour, documente une valeur `null` en cas d’échec de démarrage, sans code permettant à lui seul de distinguer panne et refus. [RequestUserAuthorization](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Application.RequestUserAuthorization.html) ne constitue toujours pas une preuve de permission pour un Player desktop. Ne jamais convertir un retour vrai non documenté sur desktop en permission acquise.

[Microsoft, confidentialité caméra et microphone](https://support.microsoft.com/en-us/windows/privacy/windows-camera-microphone-and-privacy), consulté ce jour, distingue les applications desktop des autorisations individuelles du Microsoft Store. Le plan doit fournir l’accès aux réglages système Windows et traiter un échec réel de capture sans annoncer « actif ». Si l’API choisie ne permet pas d’identifier la cause, afficher une indisponibilité avec aide d’autorisation, pas un faux diagnostic de refus. Le statut macOS peut être déterminé précisément par AVFoundation. La différence de diagnostic desktop doit être explicitée et testée avec une source de permission injectée, sans prétendre qu’un test synthétique valide le matériel Windows.
