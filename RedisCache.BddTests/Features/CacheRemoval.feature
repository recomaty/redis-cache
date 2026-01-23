Feature: Cache removal
  Scenario: Remove an entry manually
    Given a Redis cache
    When I set integer 5 under key "cache:remove:int"
    And I remove key "cache:remove:int"
    Then key "cache:remove:int" should not exist
