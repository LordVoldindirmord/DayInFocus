using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DayInFocusAPI.Binding;

public sealed class CalendarDateBinder : IModelBinderProvider, IModelBinder
{
    /// <inheritdoc/>
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType == typeof(DateOnly) ? this : null;

    /// <inheritdoc/>
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var key = bindingContext.ModelName;
        var values = bindingContext.ValueProvider.GetValue(key);

        if (values == ValueProviderResult.None)
            return Task.CompletedTask;

        bindingContext.ModelState.SetModelValue(
            key,
            values
        );

        if (values.Length == 1 && CalendarDateConverter.TryParse(
            values.FirstValue,
            out var date
        ))
            bindingContext.Result = ModelBindingResult.Success(date);
        else
            bindingContext.ModelState.AddModelError(
                key,
                $"Поле {key} должно содержать одну дату в формате yyyy-MM-dd"
            );

        return Task.CompletedTask;
    }
}