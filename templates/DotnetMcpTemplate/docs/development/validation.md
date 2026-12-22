# Validation

Three layers:

1. **Attributes on inputs** describe the JSON schema the model sees: `[Required]`, `[Range]`, `[StringLength]`,
   `[RegularExpression]`, `[EmailAddress]`, `[Url]`, `[AllowedValues]`, ... Put them on simple parameters
   (`[Range(1, 20)] int limit`) or on request records with `[property: ...]`.
2. **`ValidationFilter`** (`Core/Validation/`) checks every tool call and prompt before the handler runs: parameter attributes, request
   object properties, nested objects and collections, and `IValidatableObject` for cross-field rules. Tools answer
   with `isError: true` and a list the model can act on:

   ```text
   Invalid arguments for list_posts:
   - request.pageSize: The field PageSize must be between 1 and 50.
   - request.page: Page 200 at 50 per page skips the first 9950 posts, past the 500 limit. Narrow the
     list with ownerUserId instead of paging this deep.
   ```

   The second line is the cross-field rule in `ListPostsRequest.Validate`: an attribute sees one property,
   so a rule comparing `Page` with `PageSize` has to live in `IValidatableObject`. It runs only after every
   attribute has passed, so it may assume each field is individually in range.

   Prompts get an MCP invalid-params error. Resource URI values are validated in the resource method.
3. **Services** check rules that need data (duplicates, permissions) and throw `AppException`.

Parameters resolved from DI (services, `AppUser`, `CancellationToken`) are never validated as input.
