# Coding standards

These rules apply to all C# code in this repository. They come from `fandrolib`.

## 1. Always use curly braces

Every `if`, `else`, `for`, `foreach`, `while`, `do` and `switch` body uses curly braces, even for
one line.

## 2. Brace placement

The opening brace goes on the same line as the statement or declaration: classes, methods,
constructors, `if`, loops and so on. The closing brace goes on its own line. `else`, `catch` and
`finally` start on their own line.

```csharp
public void AddScore(int points) {
    if (points > 0) {
        this.score = this.score + points;
    }
    else {
        this.ReportError(points);
    }
}
```

## 3. Explicit types

Write the type instead of `var` whenever possible.

```csharp
List<string> names = new List<string>();
```

## 4. Use `this.`

Use `this.` for every field, property and method of the class itself.

## 5. No Windows-only code outside its place

`Fandro.Core` runs on every platform. Code for one platform goes behind an interface in
`Fandro.App`. Build paths with `Path.Combine`, never with `\` or `/` in a string.
