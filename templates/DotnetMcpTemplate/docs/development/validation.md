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
   - request.pageSize: The field pageSize must be between 1 and 50.
   ```

   Cross-field rules live in `IValidatableObject`, because an attribute sees one property and a rule
   comparing `Page` with `PageSize` needs both. `ListPostsRequest.Validate` is the example:

   ```text
   Invalid arguments for list_posts:
   - request.page: Page 200 at 50 per page skips the first 9950 posts, past the 500 limit. Narrow the
     list with ownerUserId instead of paging this deep.
   ```

   The two never appear together. `Validate` runs only after every attribute has passed, so a call with a
   `pageSize` of 99 reports the range and stops — the cross-field rule never sees it. That is deliberate:
   the rule may assume each field is individually in range, and does not have to guard against nonsense.

   Prompts get an MCP invalid-params error. Resource URI values are validated in the resource method.
3. **Services** check rules that need data (duplicates, permissions) and throw `AppException`.

Parameters resolved from DI (services, `AppUser`, `CancellationToken`) are never validated as input.
