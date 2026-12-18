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

```powershell
cd E:\git\AnkiTools\AnkiTools
dotnet run
```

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
