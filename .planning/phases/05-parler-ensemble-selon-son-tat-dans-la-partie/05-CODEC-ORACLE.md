# Oracle externe IMA-WAV — fixtures préparatoires

Préparé le 26 septembre 2026, sans capture ni accès microphone. Ce dossier complète `05-TECHNICAL-NOTES.md` : il fige quelques sorties de **FFmpeg 9.0.1 / ffprobe 9.0.1** pour le futur codec, sans constituer une implémentation ou une validation finale de la phase 5.

## Régénération

Depuis la racine du dépôt :

```sh
python3 tools/unity/voice_codec_oracle.py
```

Le script suivi par Git n'utilise que la bibliothèque standard Python, FFmpeg et ffprobe présents localement. Il écrit uniquement dans `artifacts/voice-preflight/codec-oracle-vectors/` sous le dépôt, refuse les liens symboliques dans ce chemin et vérifie la présence de l'encodeur et du décodeur `adpcm_ima_wav`. Il crée trois PCM sources synthétiques (`*.source.s16le`), leurs WAV encodés (`*.ima.wav`), les PCM décodés par FFmpeg (`*.decoded.s16le`), deux charges de bloc extraites par WAV (`*.block0.bin`, `*.block1.bin`) et `manifest.json`. Les fichiers du dossier `artifacts/` sont ignorés par Git ; un checkout neuf les recrée avec la commande ci-dessus. La note et les hashes restent suivis dans `.planning/`.

Commande d'encodage équivalente pour chaque source : `ffmpeg -y -hide_banner -loglevel error -f s16le -ar 16000 -ac 1 -i NOM.source.s16le -map_metadata -1 -c:a adpcm_ima_wav -block_size 256 NOM.ima.wav`. Le script lance ensuite `ffmpeg -y -hide_banner -loglevel error -i NOM.ima.wav -f s16le -acodec pcm_s16le -ar 16000 -ac 1 NOM.decoded.s16le`, puis lit les chunks RIFF et extrait exactement les octets `data`.

## Format et empreintes

Chaque source compte 1010 échantillons mono 16 kHz, signés 16 bits **little-endian**, soit deux blocs IMA-WAV de 256 octets et 505 échantillons par bloc. Le chunk `fmt ` porte le code `0x0011`, mono, `blockAlign=256`, 4 bits et `samplesPerBlock=505`. Le chunk `fact` annonce 1010 échantillons. Chaque WAV fait 606 octets ; chaque source et décodage brut fait 2020 octets. L'en-tête de chaque bloc est `predictor` signé 16 bits little-endian, puis `stepIndex` et octet réservé ; les codes de 4 bits suivent dans l'ordre IMA-WAV. Le manifeste contient les tailles, empreintes SHA-256 et champs d'en-tête de **chaque** fichier et bloc.

| Signal synthétique | SHA-256 WAV | SHA-256 PCM décodé |
| --- | --- | --- |
| silence | `48ef7670cb28c9d8d0f759cce2702852f06de2ae8c0401f85ab934e250b79dbc` | `f6e118ab7b102e1f870a073d03aa041553570c4a2032a3fe1cc4a1c8a7a299f0` |
| impulsions et alternance aux limites −32768/+32767 | `041bc1a1b19d4aa38dfdc316a1b920e47ccf5152225f92e9840b16d7a10e913e` | `81795ede0c2a92feae4e77abace237bd5703516f92e2f16366b341416e46d607` |
| tons 440 Hz + 1200 Hz modulés à 7 Hz | `5d6867be27693e9b68b003bc5835c53d4841db395b18ccffd9c98f7121adaaa6` | `7eefbd42f398e61611fd42b008807c102c391b49fbd9d6359e2a03e6a966444d` |

Le cas `limits` place des alternances près de la frontière entre les deux blocs ; le second bloc porte un prédicteur et un indice différents. Le ton est un signal mathématique dans la bande vocale, **pas** de la parole ni une mesure de qualité acoustique. Les hashes dépendent de cet encodeur FFmpeg précis ; une autre version peut encoder différemment même si son décodeur est compatible.

## Utilisation ultérieure du banc croisé

Pour le futur **décodeur C#**, décoder séparément `*.block0.bin` et `*.block1.bin`, concaténer les 505 échantillons signés little-endian de chaque bloc et exiger une égalité **octet pour octet** avec `*.decoded.s16le` (ou son SHA-256). Ce contrôle couvre l'échantillon initial en en-tête, l'ordre des demi-octets, la saturation, l'évolution de l'indice et la remise à l'état d'un bloc. La source PCM n'est pas la sortie attendue : l'ADPCM est avec pertes.

Pour le futur **encodeur C# à 321 échantillons / 164 octets**, empaqueter sa sortie dans un WAV IMA-WAV mono 16 kHz avec `blockAlign=164`, `samplesPerBlock=321` et `fact=321`, puis faire décoder ce WAV par FFmpeg. Vérifier les 321 échantillons, la taille, l'en-tête et la qualité numérique choisie dans le plan. L'encodeur FFmpeg 9.0.1 refuse `-block_size 164` ; aucune égalité bit à bit entre les octets *encodés* C# et FFmpeg n'est revendiquée. Le précédent décodeur FFmpeg sur un bloc construit de 164 octets est consigné dans `05-TECHNICAL-NOTES.md` et `artifacts/voice-preflight/` ; le présent oracle de 256 octets ne remplace pas ce contrôle. Aucun décodeur ou encodeur C#, flux Unity, réseau ni essai humain n'a encore été testé avec ces fixtures.
