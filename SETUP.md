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

### Étape 2 : Stocker la clé localement avec .NET User Secrets

Les **User Secrets** stockent votre clé API de manière sécurisée en dehors de votre dossier de projet. Elle ne sera **jamais commitée** dans Git.

**Dans PowerShell, naviguez vers le répertoire du projet AnkiTools :**

```powershell
cd E:\git\AnkiTools\AnkiTools
```

**Puis, stockez votre clé API :**

```powershell
dotnet user-secrets set "OpenAI:ApiKey" "sk-proj-xxxxxxxxxxxxxxx"
```

Remplacez `"sk-proj-xxxxxxxxxxxxxxx"` par votre clé API réelle.

✅ **C'est tout !** Votre clé est maintenant stockée de manière sécurisée dans :
- **Windows** : `%APPDATA%\Microsoft\UserSecrets\a986530a-307e-49c9-a0eb-71f61eae1e8f\secrets.json`
- **Mac/Linux** : `~/.microsoft/usersecrets/a986530a-307e-49c9-a0eb-71f61eae1e8f/secrets.json`

### Étape 3 : Vérifier la configuration

Pour vérifier que la clé a été stockée correctement :

```powershell
dotnet user-secrets list
```

Vous devriez voir :
```
OpenAI:ApiKey = ***
```

---

## 🔧 Configuration d'AnkiConnect

Par défaut, l'application se connecte à AnkiConnect sur `http://localhost:8765`.

Si vous utilisez une URL différente, créez un fichier `appsettings.local.json` dans le répertoire `AnkiTools` :

```json
{
  "AnkiConnect": {
	"Url": "http://votre-url:port"
  }
}
```

> ⚠️ **Important** : Ce fichier est exclu de Git (ajouté à `.gitignore`), il reste local.

---

## 🚀 Lancer l'application

```powershell
cd E:\git\AnkiTools\AnkiTools
dotnet run
```

---

## 🔐 Sécurité

### Ordre de résolution des configurations

L'application charge la configuration dans cet ordre de priorité :

1. **User Secrets** (développement local) ← Votre clé API
2. **appsettings.local.json** (développement local, exclu de Git)
3. **appsettings.json** (versionné, pour les paramètres publics)
4. **Variables d'environnement** (production)

### Points importants

- ✅ **User Secrets** ne sont jamais commitées
- ✅ **appsettings.local.json** est dans `.gitignore`
- ✅ Votre clé API ne quittera jamais votre machine
- ✅ En production, utilisez des variables d'environnement ou un gestionnaire de secrets (Azure Key Vault, AWS Secrets Manager, etc.)

---

## ❓ FAQ

**Q: Où est stockée ma clé API ?**  
R: Les User Secrets sont stockées dans votre dossier utilisateur, pas dans le répertoire du projet.

**Q: Si je clone le repo sur une autre machine, comment configure-je la clé ?**  
R: Répétez l'étape 2 ci-dessus sur la nouvelle machine.

**Q: Comment supprimer ma clé API stockée ?**  
R: Exécutez : `dotnet user-secrets remove "OpenAI:ApiKey"`  
Ou supprimez le fichier : `dotnet user-secrets clear`

**Q: Puis-je utiliser une variable d'environnement à la place ?**  
R: Oui ! L'application cherche aussi `OPENAI_API_KEY`. Mais les User Secrets sont recommandés pour le développement.

---

## 📚 Documentation complémentaire

- [Microsoft: User Secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets)
- [OpenAI API Documentation](https://platform.openai.com/docs)
- [AnkiConnect API](https://github.com/FooSoft/anki-connect)

---

**Dernière mise à jour** : Configuration pour .NET 10 avec User Secrets
