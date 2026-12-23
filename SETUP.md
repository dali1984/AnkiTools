# 🚀 Guide de configuration - AnkiTools

## 📋 Prérequis

- .NET 10 SDK installé
- PowerShell ou terminal compatible
- Clé API OpenAI (obtenue à [platform.openai.com](https://platform.openai.com))
- AnkiConnect en cours d'exécution (par défaut sur `http://localhost:8765`)

---

## 🔑 Configuration de la clé API OpenAI

### Étape 1 : Obtenir votre clé API

1. Accédez à [platform.openai.com/account/api-keys](https://platform.openai.com/account/api-keys)
2. Créez une nouvelle clé API
3. Copiez la clé (elle ne sera affichée qu'une seule fois)

### Étape 2 : Configurer le fichier `.env`

À la racine du dépôt, créez un fichier `.env` à partir de `.env.example` s'il n'existe pas déjà :

```powershell
Copy-Item .env.example .env
```

Ouvrez `.env` et renseignez votre clé :

```dotenv
OPENAI_API_KEY=votre_cle_api
```

Le fichier `.env` est ignoré par Git. Il contient néanmoins la clé en clair : protégez l'accès au fichier et ne le partagez pas. L'application cherche le `.env` dans le répertoire courant puis dans ses parents ; lancez-la depuis la racine du dépôt ou le dossier `AnkiTools`.

La clé peut aussi être fournie par la variable d'environnement `OPENAI_API_KEY` ou, pour une configuration existante, par `OpenAI:ApiKey` dans les User Secrets en développement. La priorité est : variable d'environnement `OPENAI_API_KEY`, fichier `.env`, puis `OpenAI:ApiKey`. Les valeurs vides sont ignorées.

---

## 🔧 Configuration d'AnkiConnect

Par défaut, l'application se connecte à AnkiConnect sur `http://localhost:8765`.

Pour utiliser une autre URL sans modifier le fichier versionné, définissez la variable d'environnement `AnkiConnect__Url` avant de lancer l'application :

```powershell
$env:AnkiConnect__Url = "http://votre-url:port"
```

---

## 🚀 Lancer l'application

### Interface graphique Windows

Dans Visual Studio, sélectionnez `AnkiTools.Desktop` comme projet de démarrage, ou lancez depuis la racine du dépôt :

```powershell
dotnet run --project .\AnkiTools.Desktop\AnkiTools.Desktop.csproj
```

Au premier lancement, ouvrez **Configuration** puis **Charger depuis Anki** pour ajouter les paquets existants à la liste et choisir celui par défaut. Vous pouvez aussi saisir un nom manuellement : cela ne crée pas de paquet dans Anki. Choisissez le niveau par défaut, l'adresse AnkiConnect, le modèle d'image et les options d'images et de synchronisation. Les préférences sont enregistrées dans `%LOCALAPPDATA%\AnkiTools\desktop-settings.json`, sans clé API. La clé utilise les mêmes sources que l'application console. Les réglages de l'interface sont indépendants du `appsettings.json` de la console.

L'onglet **Vocabulaire** propose le mode complet et le mode **Simple**. Pour saisir plusieurs mots dans l'interface graphique, écrivez un mot ou une expression par ligne, sans séparateur. Les lignes vides et les doublons sont supprimés automatiquement, sans tenir compte des majuscules ni des espaces en début ou fin de ligne ; la liste conservée est affichée avant confirmation. La limite est de 30 entrées différentes. En mode simple, saisissez par exemple `Haus` et `Hund` sur deux lignes, choisissez l'allemand et le paquet : l'IA propose une traduction française au recto et le mot au verso, avec l'article défini pour les noms allemands. Les fiches ne contiennent ni phrases ni images. Vérifiez les traductions et les articles dans l'aperçu avant l'ajout : l'IA peut se tromper. Après confirmation, l'application crée si nécessaire le type de note `AnkiTools Simple Vocabulary`, avec une carte dont le recto et le verso affichent uniquement leurs champs respectifs. Les autres modèles ne sont pas modifiés ; si ce type existe mais que sa structure a été modifiée, l'ajout est refusé. Le mode simple est disponible dans l'interface graphique.

L'interface demande confirmation avant les appels de génération et présente les fiches simples et les exercices de grammaire avant leur ajout. Pour le vocabulaire, une erreur sur une fiche n'interrompt pas les autres : un bilan final liste les ajouts confirmés, les échecs de génération, les doublons refusés et les résultats incertains. Vérifiez les résultats incertains dans Anki avant de réessayer. La synchronisation est demandée uniquement après l'ajout complet du lot, si l'option est activée ; en cas d'échec partiel, synchronisez manuellement les notes déjà ajoutées.

### Console

```powershell
cd E:\git\AnkiTools\AnkiTools
dotnet run
```

Choisissez le parcours de vocabulaire ou les exercices de grammaire. Pour le vocabulaire, choisissez l'anglais ou l'allemand, un paquet Anki existant et un niveau pour les phrases (par exemple A1), puis saisissez un mot, plusieurs mots séparés par des points-virgules, ou demandez à l'IA de proposer 1 à 30 mots. Dans ce dernier cas, indiquez éventuellement un domaine ; les propositions sont variables, sans garantie d'aléa uniforme ni d'absence de doublons avec votre collection. La liste est affichée avant confirmation, puis les fiches sont générées et ajoutées une par une. En cas d'échec, l'application s'arrête et indique les ajouts confirmés ; vérifiez la note concernée dans Anki avant de réessayer si l'erreur s'est produite pendant l'ajout. Les fiches de vocabulaire utilisent le type `Cloze`. La sélection et chaque fiche nécessitent des appels API qui peuvent entraîner des frais.

Vous pouvez demander une illustration générée par OpenAI pour chaque fiche ; un avertissement est affiché avant confirmation car chaque image entraîne des frais supplémentaires. Le modèle par défaut est `gpt-image-2.5-flare` et votre compte doit y avoir accès. Vous pouvez modifier `OpenAI:ImageModel` dans `appsettings.json` ou définir la variable d'environnement `OpenAI__ImageModel`. Consultez les tarifs et les modèles disponibles auprès d'OpenAI avant utilisation. L'image est enregistrée dans les médias Anki et insérée dans le champ `Text`, affiché au recto du modèle Cloze, avec une largeur maximale de 180 pixels. Le modèle de carte et son style peuvent modifier son affichage. Les notes déjà créées ne sont pas modifiées. En cas d'échec de génération ou d'enregistrement de l'image, la note correspondante n'est pas ajoutée ; si l'ajout de la note échoue ensuite, un fichier média inutilisé peut rester dans Anki. Les éventuelles notes précédentes restent dans Anki. Vérifiez la pertinence des images et des phrases : l'IA peut se tromper.

Pour que les trous soient correctement créés, chaque phrase de vocabulaire doit contenir le mot ou l'expression sous sa forme exacte. Si ce n'est pas le cas, l'application régénère les phrases, jusqu'à trois tentatives au total ; ces appels supplémentaires peuvent entraîner des frais. Si elles échouent, elle s'arrête sans ajouter la fiche de ce mot et indique les ajouts déjà confirmés.

Pour la grammaire, indiquez un paquet Anki existant, le sujet, le nombre de notes (1 à 30) et le niveau. Anki doit être ouvert avec AnkiConnect et le type de note `Advanced English Grammar In Use Activities` doit déjà exister, avec notamment le champ `Extra`. L'application vérifie les noms exacts des champs et affiche les exercices avant confirmation. Elle ne crée ni paquet ni type de note. Une note peut produire un nombre de cartes différent selon le modèle Anki.

Le champ `Extra` contient une explication générée en anglais de la règle et du choix de la forme dans la phrase. Relisez-la dans l'aperçu avant confirmation : l'IA peut se tromper. Pour la voir lors des révisions, vérifiez que le modèle de carte Anki affiche `{{Extra}}`, par exemple sur le verso. Le champ `Audio` contient la phrase complète avec la bonne réponse (sans marqueur cloze), tandis que `Question` affiche cette même réponse masquée avec `{{c1::...}}`.

Si un exercice généré ne respecte pas le format attendu, l'application régénère tout le lot, jusqu'à trois tentatives au total. Chaque tentative peut entraîner un nouvel appel API et des frais. Si toutes échouent, aucune note n'est ajoutée et la dernière erreur est affichée.

Les workflows de vocabulaire et de grammaire sont obtenus par injection de dépendances. `VocabularyWorkflow` prend en charge l'anglais et l'allemand ; `AnkiModelValidator` regroupe les vérifications Anki réutilisables. Le vocabulaire demande une confirmation de la liste avant de générer et d'ajouter les fiches ; la grammaire présente les exercices générés avant leur ajout.

La structure est définie par `AdvancedGrammarActivity` et `AdvancedGrammarActivityDefinition`, qui contient aussi le prompt et les règles de conversion. Les hypothèses actuelles sont : un identifiant unique au format UUID sans tirets, Image vide, Audio rempli avec la phrase complète, une seule bonne réponse masquée avec `{{c1::...}}`, et quatre choix séparés par des points-virgules. Les choix ne peuvent contenir ni point-virgule, ni HTML, ni esperluette. Adaptez cette définition si les modèles recto/verso de votre collection imposent d'autres règles. L'application compare les noms des champs, mais ne peut pas vérifier automatiquement la logique des modèles ou la justesse grammaticale : relisez les propositions avant de confirmer.

En cas d'erreur pendant l'envoi, l'application s'arrête et indique le nombre d'ajouts confirmés ainsi que l'identifiant concerné. Vérifiez dans Anki si cette note a été ajoutée avant de recommencer : une réponse réseau perdue peut rendre son résultat incertain, et une nouvelle génération crée de nouveaux identifiants.

Après l'ajout réussi de tout un lot, l'application demande une synchronisation AnkiConnect pour la collection active, pas uniquement pour le paquet choisi. Anki doit être configuré pour se synchroniser avec AnkiWeb ; vérifiez dans Anki le résultat et toute demande de résolution de conflit. Si l'ajout est annulé ou interrompu, aucune synchronisation automatique n'est lancée : synchronisez manuellement les éventuels ajouts partiels. En cas d'erreur de synchronisation, les notes déjà ajoutées restent dans la collection locale : il ne faut pas les recréer.

---

## 🔐 Sécurité

- Ne versionnez et ne partagez jamais votre clé ou votre fichier `.env`.
- La clé est transmise à OpenAI lors des appels API. En production, préférez une variable d'environnement ou un gestionnaire de secrets.
- Le générateur utilise actuellement OpenAI et le modèle `gpt-4o-mini`. L'interface `ICardGenerator` permet d'ajouter un autre fournisseur, mais changer de fournisseur nécessitera une implémentation et une configuration adaptées : modifier uniquement le `.env` ne suffit pas.

---

## ❓ FAQ

**Q: Si je clone le dépôt sur une autre machine, comment configurer la clé ?**  
R: Copiez `.env.example` vers `.env` puis renseignez la clé sur cette machine.

**Q: Comment supprimer ma clé locale ?**  
R: Supprimez sa valeur dans `.env`. Si elle est également définie dans une variable d'environnement ou dans les User Secrets, supprimez-la aussi de ces sources.

---

## 📚 Documentation complémentaire

- [Microsoft: User Secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets)
- [OpenAI API Documentation](https://platform.openai.com/docs)
- [AnkiConnect API](https://github.com/FooSoft/anki-connect)
